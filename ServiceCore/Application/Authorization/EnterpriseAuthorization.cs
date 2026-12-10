using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ServiceCore.Data;

namespace ServiceCore.Application.Authorization
{
    public interface IEffectivePermissionService
    {
        Task<bool> HasPermissionAsync(ClaimsPrincipal principal, string permissionKey, CancellationToken cancellationToken = default);
        Task<List<EffectivePermissionRow>> GetMatrixAsync(CancellationToken cancellationToken = default);
        Task<List<PermissionDashboardRow>> GetDashboardAsync(CancellationToken cancellationToken = default);
    }

    public record EffectivePermissionRow(string User, string Module, string Permission, string Status, string Source);
    public record PermissionDashboardRow(string PolicyName, string AdGroup, string ApplicationModule, string Permission, string Status);

    public class EffectivePermissionService : IEffectivePermissionService
    {
        private readonly ServiceCoreDbContext _db;
        public EffectivePermissionService(ServiceCoreDbContext db) => _db = db;

        public async Task<bool> HasPermissionAsync(ClaimsPrincipal principal, string permissionKey, CancellationToken cancellationToken = default)
        {
            if (principal.Identity?.IsAuthenticated != true) return false;

            var roleClaims = principal.FindAll(ClaimTypes.Role).Select(c => c.Value).Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList();
            var name = principal.FindFirstValue(ClaimTypes.Name);
            var email = principal.FindFirstValue(ClaimTypes.Email);
            var adName = principal.FindFirstValue("ad_username") ?? name;

            if (roleClaims.Contains("Admin", StringComparer.OrdinalIgnoreCase)) return true;

            var localUser = await _db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == email || u.AdUsername == adName || u.Name == name, cancellationToken);

            if (localUser != null && !localUser.IsActive) return false;

            var parts = permissionKey.Split('.', 2);
            var module = parts.Length > 0 ? parts[0] : permissionKey;
            var action = parts.Length > 1 ? parts[1] : "Read";

            var possibleKeys = new[] { permissionKey, $"{module}.FullAccess", permissionKey.Replace('.', '_'), $"{module}_Manage" };

            var explicitRolePermission = await _db.RolePermissions.AsNoTracking()
                .Where(p => roleClaims.Contains(p.RoleName) && possibleKeys.Contains(p.FeatureKey))
                .OrderBy(p => p.IsAllowed)
                .Select(p => (bool?)p.IsAllowed)
                .FirstOrDefaultAsync(cancellationToken);

            if (explicitRolePermission.HasValue) return explicitRolePermission.Value;

            var adGroupSids = principal.FindAll("ad_group_sid").Select(c => c.Value).ToList();
            var adGroupNames = principal.FindAll("ad_group").Select(c => c.Value).Concat(roleClaims).Distinct().ToList();

            var inherited = await _db.PolicyMappings.AsNoTracking()
                .Include(m => m.ActiveDirectoryGroup)
                .Where(m => m.IsEnabled)
                .Where(m => m.PermissionAction == action || m.PermissionAction == "FullAccess")
                .Where(m => m.ApplicationModule == module)
                .Where(m => m.ActiveDirectoryGroup == null
                    || (m.ActiveDirectoryGroup.ObjectSid != null && adGroupSids.Contains(m.ActiveDirectoryGroup.ObjectSid))
                    || adGroupNames.Contains(m.ActiveDirectoryGroup.SamAccountName))
                .AnyAsync(cancellationToken);

            return inherited;
        }

        public async Task<List<EffectivePermissionRow>> GetMatrixAsync(CancellationToken cancellationToken = default)
        {
            var snapshots = await _db.EffectivePermissionSnapshots.AsNoTracking()
                .OrderBy(s => s.UserKey)
                .ThenBy(s => s.Module)
                .ThenBy(s => s.Action)
                .Take(1000)
                .ToListAsync(cancellationToken);

            if (snapshots.Any())
            {
                return snapshots.Select(s => new EffectivePermissionRow(
                    s.UserKey,
                    s.Module,
                    s.Action,
                    s.IsAllowed ? "Allow" : "Deny",
                    s.Source)).ToList();
            }

            var users = await _db.Users.AsNoTracking().OrderBy(u => u.Name).Take(100).ToListAsync(cancellationToken);
            var permissions = await _db.Permissions.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Module).ThenBy(p => p.Action).Take(200).ToListAsync(cancellationToken);
            return users.SelectMany(u => permissions.Select(p => new EffectivePermissionRow(
                u.Name,
                p.Module,
                p.Action,
                "Deny",
                "None"))).ToList();
        }

        public Task<List<PermissionDashboardRow>> GetDashboardAsync(CancellationToken cancellationToken = default) =>
            _db.PolicyMappings.AsNoTracking()
                .Include(m => m.GroupPolicy)
                .Include(m => m.ActiveDirectoryGroup)
                .OrderBy(m => m.GroupPolicy != null ? m.GroupPolicy.Name : string.Empty)
                .Select(m => new PermissionDashboardRow(
                    m.GroupPolicy != null ? m.GroupPolicy.Name : "(No GPO)",
                    m.ActiveDirectoryGroup != null ? m.ActiveDirectoryGroup.SamAccountName : "(Any group)",
                    m.ApplicationModule,
                    m.PermissionAction,
                    m.IsEnabled ? "Enabled" : "Disabled"))
                .ToListAsync(cancellationToken);
    }

    public class PermissionRequirement : IAuthorizationRequirement
    {
        public PermissionRequirement(string permissionKey) => PermissionKey = permissionKey;
        public string PermissionKey { get; }
    }

    public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly IEffectivePermissionService _permissions;
        public PermissionAuthorizationHandler(IEffectivePermissionService permissions) => _permissions = permissions;

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
        {
            if (await _permissions.HasPermissionAsync(context.User, requirement.PermissionKey))
            {
                context.Succeed(requirement);
            }
        }
    }

    public class DynamicPermissionPolicyProvider : DefaultAuthorizationPolicyProvider
    {
        public DynamicPermissionPolicyProvider(IOptions<AuthorizationOptions> options) : base(options) { }

        public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            var existing = await base.GetPolicyAsync(policyName);
            if (existing != null) return existing;

            if (!policyName.Contains('.') && !policyName.Contains('_')) return null;

            return new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(policyName))
                .Build();
        }
    }

    public class EnterpriseClaimsTransformation : IClaimsTransformation
    {
        private readonly IServiceScopeFactory _scopeFactory;
        public EnterpriseClaimsTransformation(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

        public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
        {
            if (principal.Identity?.IsAuthenticated != true || principal.Identity is not ClaimsIdentity identity)
            {
                return principal;
            }

            if (identity.HasClaim(c => c.Type == "enterprise_claims_loaded")) return principal;

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                var ct = cts.Token;

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();
                var name = principal.FindFirstValue(ClaimTypes.Name);
                var email = principal.FindFirstValue(ClaimTypes.Email);

                var localUser = await db.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Email == email || u.AdUsername == name || u.Name == name, ct);

                if (localUser != null)
                {
                    identity.AddClaim(new Claim("local_user_id", localUser.Id.ToString()));
                    if (!string.IsNullOrWhiteSpace(localUser.AdUsername)) identity.AddClaim(new Claim("ad_username", localUser.AdUsername));
                    if (!string.IsNullOrWhiteSpace(localUser.Role) && !principal.IsInRole(localUser.Role)) identity.AddClaim(new Claim(ClaimTypes.Role, localUser.Role));
                }

                var adUser = await db.ActiveDirectoryUsers.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Email == email || u.SamAccountName == name || u.UserPrincipalName == email, ct);

                if (adUser != null)
                {
                    identity.AddClaim(new Claim("ad_object_guid", adUser.ObjectGuid));
                    if (!string.IsNullOrWhiteSpace(adUser.ObjectSid)) identity.AddClaim(new Claim("ad_sid", adUser.ObjectSid));
                    identity.AddClaim(new Claim("ad_username", adUser.SamAccountName));

                    var groups = await db.ActiveDirectoryUserGroups.AsNoTracking()
                        .Include(g => g.ActiveDirectoryGroup)
                        .Where(g => g.ActiveDirectoryUserId == adUser.Id)
                        .Select(g => g.ActiveDirectoryGroup)
                        .ToListAsync(ct);

                    foreach (var group in groups)
                    {
                        identity.AddClaim(new Claim("ad_group", group.SamAccountName));
                        if (!string.IsNullOrWhiteSpace(group.ObjectSid)) identity.AddClaim(new Claim("ad_group_sid", group.ObjectSid));
                        if (!principal.IsInRole(group.SamAccountName)) identity.AddClaim(new Claim(ClaimTypes.Role, group.SamAccountName));
                    }
                }
            }
            catch
            {
                // Ignore transient DB connection timeouts during claims transformation
            }
            finally
            {
                if (!identity.HasClaim(c => c.Type == "enterprise_claims_loaded"))
                {
                    identity.AddClaim(new Claim("enterprise_claims_loaded", "true"));
                }
            }

            return principal;
        }
    }
}
