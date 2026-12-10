using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Constants;
using ServiceCore.Data;
using ServiceCore.Models;
using ServiceCore.Services;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class OrgChartController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IPermissionService _permissionService;
        private readonly IPasswordHasher<User> _passwordHasher;

        public OrgChartController(
            ServiceCoreDbContext db,
            IPermissionService permissionService,
            IPasswordHasher<User> passwordHasher)
        {
            _db = db;
            _permissionService = permissionService;
            _passwordHasher = passwordHasher;
        }

        public class OrgNodeViewModel
        {
            public User User { get; set; } = null!;
            public List<OrgNodeViewModel> Children { get; set; } = new();
            public int TotalTeamCount => Children.Count + Children.Sum(c => c.TotalTeamCount);
        }

        public class OrgDepartmentGroupViewModel
        {
            public string DepartmentName { get; set; } = "General";
            public string? HeadName { get; set; }
            public int TotalCount { get; set; }
            public List<OrgNodeViewModel> Roots { get; set; } = new();
        }

        public class OrgChartPageViewModel
        {
            public List<User> TopExecutives { get; set; } = new();
            public List<OrgDepartmentGroupViewModel> Departments { get; set; } = new();
            public List<OrgDepartmentGroupViewModel> BiovitaDepartments { get; set; } = new();
            public int SgGroupTotalMembers { get; set; }
            public int BiovitaTotalMembers { get; set; }
            public int TotalMembers { get; set; }
        }

        private static bool IsBiovitaLocation(User u)
        {
            var loc = u.Location?.Name?.Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(loc)) return false;
            return loc.Contains("biovita") || loc.Contains("tiaa") || loc.Contains("igenet");
        }

        private static bool IsSystemAdmin(User u) =>
            string.Equals(u.Name, "System Admin", StringComparison.OrdinalIgnoreCase)
            || string.Equals(u.Name, "System (Assets)", StringComparison.OrdinalIgnoreCase)
            || string.Equals(u.Department, "System Admin", StringComparison.OrdinalIgnoreCase)
            || string.Equals(u.Email, "admin@servicecore.local", StringComparison.OrdinalIgnoreCase)
            || string.Equals(u.AdUsername, "admin", StringComparison.OrdinalIgnoreCase);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var allNonSysAdmin = await _db.Users
                .Include(u => u.Location)
                .Include(u => u.ReportsTo)
                .AsNoTracking()
                .Where(u => u.IsActive)
                .OrderBy(u => u.OrgChartOrder)
                .ThenBy(u => u.Name)
                .ToListAsync();

            allNonSysAdmin = allNonSysAdmin.Where(u => !IsSystemAdmin(u)).ToList();

            var orgUsers = allNonSysAdmin.Where(u => !u.IsHiddenFromOrgChart).ToList();

            // Top of chart: explicit IsOrgTop users, or first root user if none marked yet
            var topUsers = orgUsers
                .Where(u => u.IsOrgTop)
                .OrderBy(u => u.OrgChartOrder)
                .ThenBy(u => u.Id)
                .ToList();

            if (!topUsers.Any() && orgUsers.Any())
            {
                var firstTop = orgUsers
                    .Where(u => u.ReportsToId == null)
                    .OrderBy(u => u.OrgChartOrder)
                    .ThenBy(u => u.Id)
                    .FirstOrDefault() ?? orgUsers.First();
                topUsers.Add(firstTop);
            }

            var topIds = topUsers.Select(u => u.Id).ToHashSet();
            var deptUsers = orgUsers.Where(u => !topIds.Contains(u.Id)).ToList();

            var biovitaUsers = deptUsers.Where(IsBiovitaLocation).ToList();
            var sgUsers = deptUsers.Where(u => !IsBiovitaLocation(u)).ToList();

            var vm = new OrgChartPageViewModel
            {
                TopExecutives = topUsers,
                TotalMembers = orgUsers.Count,
                SgGroupTotalMembers = topUsers.Count + sgUsers.Count,
                BiovitaTotalMembers = biovitaUsers.Count,
                Departments = BuildDepartmentGroups(sgUsers),
                BiovitaDepartments = BuildDepartmentGroups(biovitaUsers)
            };

            bool isAdmin = User.IsInRole("Admin");
            ViewBag.CanAdd = isAdmin || await _permissionService.HasPermissionAsync(User, Permissions.OrgChart_Create);
            ViewBag.CanEdit = isAdmin || await _permissionService.HasPermissionAsync(User, Permissions.OrgChart_Edit);
            ViewBag.CanDelete = isAdmin || await _permissionService.HasPermissionAsync(User, Permissions.OrgChart_Delete);
            ViewBag.CanManageUsers = isAdmin || await _permissionService.HasPermissionAsync(User, Permissions.Users_Manage);

            ViewBag.AllUsers = allNonSysAdmin;
            ViewBag.HiddenUsers = allNonSysAdmin.Where(u => u.IsHiddenFromOrgChart).ToList();
            ViewBag.Departments = await _db.Departments.AsNoTracking().OrderBy(d => d.Name).Select(d => d.Name).ToListAsync();
            ViewBag.Locations = await _db.Locations.AsNoTracking().OrderBy(l => l.Name).ToListAsync();
            ViewBag.Roles = await _db.Roles.AsNoTracking().OrderBy(r => r.Name).Select(r => r.Name).ToListAsync();

            return View(vm);
        }

        private static List<OrgDepartmentGroupViewModel> BuildDepartmentGroups(List<User> users)
        {
            var result = new List<OrgDepartmentGroupViewModel>();
            var deptGroups = users
                .GroupBy(u => string.IsNullOrWhiteSpace(u.Department) ? "General" : u.Department.Trim())
                .OrderBy(g => g.Key == "General" ? 1 : 0)
                .ThenBy(g => g.Key)
                .ToList();

            foreach (var grp in deptGroups)
            {
                var members = grp.ToList();
                var memberIds = members.Select(m => m.Id).ToHashSet();
                var nodeMap = members.ToDictionary(m => m.Id, m => new OrgNodeViewModel { User = m });
                var roots = new List<OrgNodeViewModel>();

                foreach (var m in members)
                {
                    var node = nodeMap[m.Id];
                    if (m.ReportsToId.HasValue && m.ReportsToId.Value != m.Id && memberIds.Contains(m.ReportsToId.Value))
                    {
                        nodeMap[m.ReportsToId.Value].Children.Add(node);
                    }
                    else
                    {
                        roots.Add(node);
                    }
                }

                roots = roots
                    .OrderByDescending(r => r.TotalTeamCount)
                    .ThenBy(r => r.User.OrgChartOrder)
                    .ThenBy(r => r.User.Name)
                    .ToList();

                SortChildrenRecursively(roots);

                result.Add(new OrgDepartmentGroupViewModel
                {
                    DepartmentName = grp.Key,
                    HeadName = roots.FirstOrDefault()?.User.Name,
                    TotalCount = members.Count,
                    Roots = roots
                });
            }

            return result;
        }

        private static void SortChildrenRecursively(List<OrgNodeViewModel> nodes)
        {
            foreach (var n in nodes)
            {
                if (n.Children.Any())
                {
                    n.Children = n.Children
                        .OrderByDescending(c => c.TotalTeamCount)
                        .ThenBy(c => c.User.OrgChartOrder)
                        .ThenBy(c => c.User.Name)
                        .ToList();
                    SortChildrenRecursively(n.Children);
                }
            }
        }

        [HttpGet]
        public async Task<IActionResult> Profile(int id)
        {
            var user = await _db.Users
                .Include(u => u.Location)
                .Include(u => u.ReportsTo)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null || IsSystemAdmin(user))
                return NotFound();

            var directReports = await _db.Users
                .AsNoTracking()
                .Where(u => u.IsActive && !u.IsHiddenFromOrgChart && u.ReportsToId == id)
                .OrderBy(u => u.OrgChartOrder)
                .ThenBy(u => u.Name)
                .ToListAsync();

            ViewBag.DirectReports = directReports;
            ViewBag.CanManageUsers = User.IsInRole("Admin") || await _permissionService.HasPermissionAsync(User, Permissions.Users_Manage);

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(
            int? existingUserId,
            string? name,
            string? email,
            string? position,
            string? phoneNumber,
            string? department,
            int? locationId,
            string? role,
            int? reportsToId,
            bool isOrgTop = false,
            int orgChartOrder = 0)
        {
            if (existingUserId.HasValue && existingUserId.Value > 0)
            {
                var existing = await _db.Users.FindAsync(existingUserId.Value);
                if (existing == null || IsSystemAdmin(existing)) return NotFound();

                existing.IsHiddenFromOrgChart = false;
                if (!string.IsNullOrWhiteSpace(position)) existing.Position = position.Trim();
                if (!string.IsNullOrWhiteSpace(phoneNumber)) existing.PhoneNumber = phoneNumber.Trim();
                if (!string.IsNullOrWhiteSpace(department)) existing.Department = department.Trim();
                if (locationId.HasValue) existing.LocationId = locationId.Value == 0 ? null : locationId;
                existing.ReportsToId = reportsToId == existing.Id ? null : reportsToId;
                existing.IsOrgTop = isOrgTop;
                existing.OrgChartOrder = orgChartOrder;

                await _db.SaveChangesAsync();
                TempData["Success"] = $"'{existing.Name}' updated in Organization Chart.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Name and Email are required to add a new member.";
                return RedirectToAction(nameof(Index));
            }

            if (await _db.Users.AnyAsync(u => u.Email == email.Trim()))
            {
                TempData["Error"] = $"A user with email '{email.Trim()}' already exists.";
                return RedirectToAction(nameof(Index));
            }

            var newUser = new User
            {
                Name = name.Trim(),
                Email = email.Trim(),
                Position = string.IsNullOrWhiteSpace(position) ? null : position.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
                Department = string.IsNullOrWhiteSpace(department) ? null : department.Trim(),
                LocationId = locationId.HasValue && locationId.Value > 0 ? locationId : null,
                Role = string.IsNullOrWhiteSpace(role) ? "User" : role.Trim(),
                ReportsToId = reportsToId,
                IsOrgTop = isOrgTop,
                OrgChartOrder = orgChartOrder,
                IsHiddenFromOrgChart = false,
                IsActive = true
            };
            var tempPass = Guid.NewGuid().ToString("N").Substring(0, 8) + "Sg!1";
            newUser.PasswordHash = _passwordHasher.HashPassword(newUser, tempPass);

            _db.Users.Add(newUser);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"'{newUser.Name}' added to Team & Users and Organization Chart.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateMember(
            int id,
            string name,
            string email,
            string? position,
            string? phoneNumber,
            string? department,
            int? locationId,
            int? reportsToId,
            bool isOrgTop = false,
            int orgChartOrder = 0)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null || IsSystemAdmin(user)) return NotFound();

            if (!string.IsNullOrWhiteSpace(name)) user.Name = name.Trim();
            if (!string.IsNullOrWhiteSpace(email)) user.Email = email.Trim();
            user.Position = string.IsNullOrWhiteSpace(position) ? null : position.Trim();
            user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
            user.Department = string.IsNullOrWhiteSpace(department) ? null : department.Trim();
            user.LocationId = locationId.HasValue && locationId.Value > 0 ? locationId : null;
            user.ReportsToId = reportsToId == id ? null : reportsToId;
            user.IsOrgTop = isOrgTop;
            user.OrgChartOrder = orgChartOrder;

            await _db.SaveChangesAsync();
            TempData["Success"] = $"Updated '{user.Name}' in Organization Chart.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveMember(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null || IsSystemAdmin(user)) return NotFound();

            user.IsHiddenFromOrgChart = true;
            user.IsOrgTop = false;
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Removed '{user.Name}' from the Organization Chart.";
            return RedirectToAction(nameof(Index));
        }
    }
}
