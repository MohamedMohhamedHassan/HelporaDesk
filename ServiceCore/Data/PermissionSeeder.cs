using ServiceCore.Constants;
using ServiceCore.Models;
using Microsoft.EntityFrameworkCore;

namespace ServiceCore.Data
{
    public static class PermissionSeeder
    {
        public static async Task SeedAsync(ServiceCoreDbContext db)
        {
            var roles = await db.Roles.ToListAsync();
            if (!roles.Any()) return; // Should be seeded by main logic first

            // 1. Ensure Admin, Agent, User roles exist (redundant check but safe)
            // Assumes roles are already seeded by Program.cs main block

            var allPermissions = Permissions.All;

            // Seed Admin Permissions (All True)
            await EnsurePermissionsForRole(db, "Admin", allPermissions, true);

            await EnsurePermissionsForRole(db, "Team Leader", new List<string>
            {
                Permissions.Dashboard_TeamLeader_View,
                Permissions.Projects_View,
                Permissions.Projects_Create,
                Permissions.Projects_EditOwn,
                Permissions.Projects_EditContent,
                Permissions.Projects_EditTeam,
                Permissions.Tasks_View,
                Permissions.Tasks_Create,
                Permissions.Tasks_EditOwn,
                Permissions.Tasks_EditContent,
                Permissions.Tasks_EditTeam,
                Permissions.Tasks_UploadAttachment,
                Permissions.Tasks_DownloadAttachment,
                Permissions.Tasks_PreviewAttachment,
                Permissions.Tickets_ViewAttachment,
                Permissions.Contracts_ViewAttachment,
                Permissions.Solutions_ViewAttachment,
                Permissions.Locations_View,
                Permissions.TeamMembers_ViewAllDepartments,
                Permissions.Search_Global
            }, true);

            // Seed Agent/Technical Permissions (Locations View)
            var locationViewPermissions = new List<string> { Permissions.Locations_View };
            await EnsurePermissionsForRole(db, "Agent", locationViewPermissions, true);
            await EnsurePermissionsForRole(db, "Technical", locationViewPermissions, true);
            await EnsurePermissionsForRole(db, "Team Leader", locationViewPermissions, true);

            // Seed Agent Permissions (Tickets + Assets + Users View)
            var agentPermissions = new List<string> 
            { 
                Permissions.Tickets_View, Permissions.Tickets_Create, Permissions.Tickets_Edit, Permissions.Tickets_Manage,
                Permissions.Tickets_ViewAttachment, Permissions.Tickets_DeleteAttachment,
                Permissions.Assets_View, Permissions.Assets_Manage, Permissions.Assets_Export,
                Permissions.Users_View,
                Permissions.Solutions_View, Permissions.Solutions_Manage,
                Permissions.Solutions_ViewAttachment, Permissions.Solutions_DeleteAttachment,
                Permissions.Contracts_View,
                Permissions.Contracts_ViewAttachment, Permissions.Contracts_DeleteAttachment,
                Permissions.Projects_View, Permissions.Projects_EditOwn,
                Permissions.Tasks_View, Permissions.Tasks_EditOwn,
                Permissions.OrgChart_View,
                Permissions.Search_Global
            };
            await EnsurePermissionsForRole(db, "Agent", agentPermissions, true);
            await EnsurePermissionsForRole(db, "Technical", agentPermissions, true);

            // Seed User Permissions (Basic View/Create)
            var userPermissions = new List<string>
            {
                Permissions.Tickets_View, Permissions.Tickets_Create, Permissions.Tickets_ViewAttachment,
                Permissions.Solutions_View, Permissions.Solutions_ViewAttachment,
                Permissions.Projects_View,
                Permissions.Tasks_View, Permissions.Tasks_DownloadAttachment, Permissions.Tasks_PreviewAttachment,
                Permissions.OrgChart_View,
                Permissions.Dashboard_User_View
            };
            await EnsurePermissionsForRole(db, "User", userPermissions, true);
        }

        private static async Task EnsurePermissionsForRole(ServiceCoreDbContext db, string roleName, List<string> permissions, bool isAllowed)
        {
            var existing = await db.RolePermissions
                .Where(p => p.RoleName == roleName)
                .Select(p => p.FeatureKey)
                .ToListAsync();

            var missing = permissions.Except(existing).ToList();

            if (missing.Any())
            {
                var newPermissions = missing.Select(feature => new RolePermission
                {
                    RoleName = roleName,
                    FeatureKey = feature,
                    IsAllowed = isAllowed
                });

                db.RolePermissions.AddRange(newPermissions);
                await db.SaveChangesAsync();
            }
        }
    }
}
