using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Application.Authorization;
using ServiceCore.Data;
using ServiceCore.Infrastructure.ActiveDirectory;
using ServiceCore.Infrastructure.Repositories;
using ServiceCore.Models;

namespace ServiceCore.Controllers.Api.Admin
{
    [ApiController]
    [Authorize(Policy = ServiceCore.Constants.Permissions.ActiveDirectory_View)]
    [Route("api/admin")]
    public class EnterpriseAdminApiController : ControllerBase
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IEffectivePermissionService _permissions;

        public EnterpriseAdminApiController(ServiceCoreDbContext db, IEffectivePermissionService permissions)
        {
            _db = db;
            _permissions = permissions;
        }

        [HttpGet("ad/users")]
        public Task<List<ActiveDirectoryUser>> Users() => _db.ActiveDirectoryUsers.AsNoTracking().OrderBy(u => u.SamAccountName).ToListAsync();

        [HttpGet("ad/groups")]
        public Task<List<ActiveDirectoryGroup>> Groups() => _db.ActiveDirectoryGroups.AsNoTracking().OrderBy(g => g.Name).ToListAsync();

        [HttpGet("ad/ous")]
        public Task<List<ActiveDirectoryOrganizationalUnit>> Ous() => _db.ActiveDirectoryOrganizationalUnits.AsNoTracking().OrderBy(o => o.DistinguishedName).ToListAsync();

        [HttpGet("gpos")]
        public Task<List<GroupPolicy>> Gpos() => _db.GroupPolicies.AsNoTracking().OrderBy(g => g.Name).ToListAsync();

        [HttpPost("sync/start")]
        public async Task<ActionResult<SyncJob>> StartSync([FromServices] IPermissionSyncOrchestrator orchestrator, CancellationToken cancellationToken)
        {
            var job = await orchestrator.RunAsync("Manual", cancellationToken);
            return Ok(job);
        }

        [HttpGet("sync/jobs")]
        public Task<List<SyncJob>> SyncJobs([FromServices] ISyncJobRepository jobs) => jobs.RecentAsync(100);

        [HttpGet("permissions/dashboard")]
        public Task<List<PermissionDashboardRow>> PermissionDashboard() => _permissions.GetDashboardAsync();

        [HttpGet("permissions/matrix")]
        public Task<List<EffectivePermissionRow>> PermissionMatrix() => _permissions.GetMatrixAsync();

        [HttpPost("permissions/mappings")]
        public async Task<ActionResult<PolicyMapping>> CreateMapping([FromServices] IPermissionMappingRepository mappings, PolicyMapping mapping)
        {
            mapping.CreatedAt = DateTime.UtcNow;
            mapping.UpdatedAt = DateTime.UtcNow;
            return Ok(await mappings.AddAsync(mapping));
        }

        [HttpPut("permissions/mappings/{id:int}")]
        public async Task<IActionResult> UpdateMapping(int id, [FromServices] IPermissionMappingRepository mappings, PolicyMapping mapping)
        {
            mapping.Id = id;
            return await mappings.UpdateAsync(mapping) ? NoContent() : NotFound();
        }

        [HttpDelete("permissions/mappings/{id:int}")]
        public async Task<IActionResult> DeleteMapping(int id, [FromServices] IPermissionMappingRepository mappings) =>
            await mappings.DeleteAsync(id) ? NoContent() : NotFound();

        [HttpGet("reports/user-permissions")]
        public Task<List<EffectivePermissionRow>> UserPermissionsReport() => _permissions.GetMatrixAsync();

        [HttpGet("reports/group-permissions")]
        public async Task<IActionResult> GroupPermissionsReport()
        {
            var data = await _db.PolicyMappings.AsNoTracking()
                .Include(m => m.ActiveDirectoryGroup)
                .Where(m => m.ActiveDirectoryGroupId != null)
                .Select(m => new
                {
                    Group = m.ActiveDirectoryGroup!.SamAccountName,
                    m.ApplicationModule,
                    Permission = m.PermissionAction,
                    m.IsEnabled
                })
                .ToListAsync();
            return Ok(data);
        }

        [HttpGet("reports/gpo-mappings")]
        public Task<List<PermissionDashboardRow>> GpoMappingReport() => _permissions.GetDashboardAsync();

        [HttpGet("reports/effective-permissions")]
        public Task<List<EffectivePermissionRow>> EffectivePermissionsReport() => _permissions.GetMatrixAsync();

        [HttpGet("reports/security-audit")]
        public Task<List<AuditLog>> SecurityAuditReport([FromServices] IAuditLogRepository auditLogs) => auditLogs.RecentAsync(500);
    }
}
