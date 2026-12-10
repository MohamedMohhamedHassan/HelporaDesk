using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Services
{
    public class UserSelectionService : IUserSelectionService
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IPermissionService _permissionService;

        public UserSelectionService(ServiceCoreDbContext db, IPermissionService permissionService)
        {
            _db = db;
            _permissionService = permissionService;
        }

        public async Task<List<User>> GetTeamMemberCandidatesAsync(ClaimsPrincipal principal)
        {
            var query = _db.Users.AsNoTracking().Where(u => u.IsActive);

            var canSelectAcrossDepartments = IsSuperAdmin(principal)
                || await _permissionService.HasPermissionAsync(principal, ServiceCore.Constants.Permissions.TeamMembers_ViewAllDepartments)
                || await _permissionService.HasPermissionAsync(principal, ServiceCore.Constants.Permissions.Projects_Create)
                || await _permissionService.HasPermissionAsync(principal, ServiceCore.Constants.Permissions.Tasks_Create);

            if (!canSelectAcrossDepartments)
            {
                var department = await GetCurrentUserDepartmentAsync(principal);
                if (!string.IsNullOrWhiteSpace(department))
                {
                    query = query.Where(u => u.Department != null && u.Department.Trim() == department);
                }
            }

            return await query.OrderBy(u => u.Name).ToListAsync();
        }

        public async Task<List<User>> GetSelectableUsersAsync(ClaimsPrincipal principal)
        {
            return await _db.Users
                .AsNoTracking()
                .Where(u => u.IsActive)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public List<User> FilterActiveUsers(IEnumerable<User> users)
        {
            return users
                .Where(u => u.IsActive)
                .OrderBy(u => u.Name)
                .ToList();
        }

        public async Task<bool> AreValidTeamMemberIdsAsync(ClaimsPrincipal principal, IEnumerable<int> userIds)
        {
            var ids = userIds?.Distinct().ToList() ?? new List<int>();
            if (ids.Count == 0) return true;

            var allowedIds = (await GetTeamMemberCandidatesAsync(principal)).Select(u => u.Id).ToHashSet();
            return ids.All(id => allowedIds.Contains(id));
        }

        private static bool IsSuperAdmin(ClaimsPrincipal principal)
        {
            return principal.IsInRole("Admin");
        }

        private async Task<string?> GetCurrentUserDepartmentAsync(ClaimsPrincipal principal)
        {
            var userId = int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            if (userId == 0) return null;

            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            return user?.Department?.Trim();
        }
    }
}
