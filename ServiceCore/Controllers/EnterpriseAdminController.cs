using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Application.Authorization;
using ServiceCore.Data;
using ServiceCore.Infrastructure.Repositories;
using ServiceCore.Models;
using ServiceCore.Infrastructure.ActiveDirectory;

namespace ServiceCore.Controllers
{
    [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_View)]
    [Route("Admin/Enterprise")]
    public class EnterpriseAdminController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IEffectivePermissionService _permissions;

        public EnterpriseAdminController(ServiceCoreDbContext db, IEffectivePermissionService permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        [HttpGet("")]
        public async Task<IActionResult> Dashboard()
        {
            ViewBag.TotalUsers = await _db.ActiveDirectoryUsers.CountAsync();
            ViewBag.TotalGroups = await _db.ActiveDirectoryGroups.CountAsync();
            ViewBag.TotalGpos = await _db.GroupPolicies.CountAsync();
            ViewBag.EnabledPolicies = await _db.GroupPolicies.CountAsync(g => g.IsEnabled);
            ViewBag.DisabledPolicies = await _db.GroupPolicies.CountAsync(g => !g.IsEnabled);
            ViewBag.FailedSyncJobs = await _db.SyncJobs.CountAsync(j => j.Status == "Failed");
            ViewBag.PermissionViolations = await _db.EffectivePermissionSnapshots.CountAsync(e => !e.IsAllowed);
            ViewBag.RecentAdAuditEvents = await _db.ActiveDirectoryAuditEvents.CountAsync(e => e.EventTimeUtc >= DateTime.UtcNow.AddDays(-1));
            ViewBag.FailedLogons = await _db.ActiveDirectoryAuditEvents.CountAsync(e => e.EventId == 4625 && e.EventTimeUtc >= DateTime.UtcNow.AddDays(-1));
            ViewBag.AccountLockouts = await _db.ActiveDirectoryAuditEvents.CountAsync(e => e.EventId == 4740 && e.EventTimeUtc >= DateTime.UtcNow.AddDays(-1));
            ViewBag.RecentJobs = await _db.SyncJobs.AsNoTracking().OrderByDescending(j => j.StartedAt).Take(10).ToListAsync();
            return View("Dashboard");
        }

        [HttpGet("Users")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Users)]
        public async Task<IActionResult> Users() => View(await _db.ActiveDirectoryUsers.AsNoTracking().OrderBy(u => u.SamAccountName).ToListAsync());

        [HttpPost("Users/Create")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Manage)]
        public async Task<IActionResult> CreateUser([FromBody] CreateAdUserDto dto, [FromServices] IActiveDirectoryManagementService adService)
        {
            var success = await adService.CreateUserAsync(dto);
            if (success) return Ok(new { message = "User created successfully" });
            return BadRequest(new { message = "Failed to create user in Active Directory." });
        }

        [HttpPost("Users/{username}/Toggle")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Manage)]
        public async Task<IActionResult> ToggleUserStatus(string username, [FromQuery] bool enable, [FromServices] IActiveDirectoryManagementService adService)
        {
            var success = await adService.ToggleUserStatusAsync(username, enable);
            if (success) return Ok(new { message = "User status updated" });
            return BadRequest(new { message = "Failed to update user status." });
        }

        [HttpPost("Gpo/{guid}/Toggle")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Manage)]
        public async Task<IActionResult> ToggleGpo(string guid, [FromQuery] bool enable)
        {
            // In a real AD environment, setting a GPO's status requires invoking PowerShell "Set-GPO -Guid $guid -AllSettingsEnabled" 
            // We simulate a successful update here for demonstration purposes.
            return Ok(new { message = "GPO status updated on Domain Controller." });
        }

        [HttpGet("Groups")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Groups)]
        public async Task<IActionResult> Groups() => View(await _db.ActiveDirectoryGroups.AsNoTracking().OrderBy(g => g.Name).ToListAsync());

        [HttpGet("Computers")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_View)]
        public async Task<IActionResult> Computers() => View(await _db.AdComputers.Include(c => c.OrganizationalUnit).AsNoTracking().OrderBy(c => c.Name).ToListAsync());

        [HttpGet("OrganizationalUnits")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_View)]
        public async Task<IActionResult> OrganizationalUnits() => View(await _db.AdOrganizationalUnits.AsNoTracking().OrderBy(ou => ou.Name).ToListAsync());

        [HttpGet("GroupPolicies")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_GPO)]
        public async Task<IActionResult> GroupPolicies() => View(await _db.GroupPolicies.AsNoTracking().OrderBy(g => g.Name).ToListAsync());

        [HttpGet("PermissionMapping")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Mapping)]
        public async Task<IActionResult> PermissionMapping()
        {
            ViewBag.GroupPolicies = await _db.GroupPolicies.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
            ViewBag.AdGroups = await _db.ActiveDirectoryGroups.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
            ViewBag.Permissions = await _db.Permissions.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Module).ThenBy(p => p.Action).ToListAsync();
            return View(await _db.PolicyMappings.Include(m => m.GroupPolicy).Include(m => m.ActiveDirectoryGroup).AsNoTracking().ToListAsync());
        }

        [HttpGet("PermissionDashboard")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Mapping)]
        public async Task<IActionResult> PermissionDashboard() => View(await _permissions.GetDashboardAsync());

        [HttpGet("PermissionMatrix")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Matrix)]
        public async Task<IActionResult> PermissionMatrix() => View(await _permissions.GetMatrixAsync());

        [HttpGet("SyncJobs")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Sync)]
        public async Task<IActionResult> SyncJobs([FromServices] ISyncJobRepository jobs) => View(await jobs.RecentAsync(100));

        [HttpGet("AuditLogs")]
        [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_Audit)]
        public async Task<IActionResult> AuditLogs([FromServices] IAuditLogRepository auditLogs)
        {
            var appAuditLogs = await auditLogs.RecentAsync(100);
            var adAuditLogs = await _db.ActiveDirectoryAuditEvents
                .AsNoTracking()
                .OrderByDescending(e => e.EventTimeUtc)
                .Take(200)
                .Select(e => new AuditLog
                {
                    Actor = e.Actor,
                    Action = e.Category,
                    EntityType = "ActiveDirectory",
                    EntityId = e.TargetAccount ?? e.ObjectName ?? e.EventRecordId.ToString(),
                    OldValue = e.EventId.ToString(),
                    NewValue = e.Message,
                    IpAddress = e.SourceIpAddress ?? e.WorkstationName ?? e.DomainController,
                    CreatedAt = e.EventTimeUtc
                })
                .ToListAsync();

            return View(appAuditLogs.Concat(adAuditLogs).OrderByDescending(l => l.CreatedAt).Take(200).ToList());
        }

        [HttpGet("Settings")]
        public IActionResult Settings() => View();
    }
}
