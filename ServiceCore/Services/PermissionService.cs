using Microsoft.EntityFrameworkCore;
using ServiceCore.Constants;
using ServiceCore.Data;
using System.Security.Claims;

namespace ServiceCore.Services
{
    public class PermissionService : IPermissionService
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IConfiguration _configuration;

        public PermissionService(ServiceCoreDbContext db, IConfiguration configuration)
        {
            _db = db;
            _configuration = configuration;
        }

        public async Task<bool> HasPermissionAsync(ClaimsPrincipal user, string permission)
        {
            if (user?.Identity?.IsAuthenticated != true) return false;

            var role = user.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(role)) return false;

            return await HasPermissionAsync(role, permission);
        }

        public async Task<bool> HasPermissionAsync(string role, string permission)
        {
            // Admin always has access
            if (role == "Admin") return true;

            if (_configuration.GetValue<bool>("AccessControl:AppendOnlyHistoryEnabled"))
            {
                // New decisions are append-only. The newest decision wins while the
                // legacy RolePermissions row remains an immutable baseline.
                var historicalDecision = await _db.RolePermissionHistory
                    .Where(p => p.RoleName == role && p.FeatureKey == permission)
                    .OrderByDescending(p => p.Id)
                    .Select(p => (bool?)p.IsAllowed)
                    .FirstOrDefaultAsync();

                if (historicalDecision.HasValue)
                    return historicalDecision.Value;
            }

            // Fall back to the existing role-permission baseline.
            var isAllowed = await _db.RolePermissions
                .Where(p => p.RoleName == role && p.FeatureKey == permission)
                .Select(p => (bool?)p.IsAllowed)
                .FirstOrDefaultAsync();

            // Default to FALSE if not found or explicitly set to false
            return isAllowed ?? false;
        }
    }
}
