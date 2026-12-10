using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations
{
    /// <inheritdoc />
    public partial class AddAIChatPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Seed AIChat_View permission for all existing roles that have at least one permission.
            // Admins bypass permission checks, so they are excluded here (they get it by default).
            migrationBuilder.Sql(@"
-- Grant AIChat_View to every role that already has any permission in the system
INSERT INTO [RolePermissions] ([RoleName], [FeatureKey], [IsAllowed])
SELECT DISTINCT rp.[RoleName], 'AIChat_View', 1
FROM [RolePermissions] rp
WHERE rp.[RoleName] NOT IN ('Admin', 'Administrator')
  AND NOT EXISTS (
      SELECT 1
      FROM [RolePermissions] existing
      WHERE existing.[RoleName] = rp.[RoleName]
        AND existing.[FeatureKey] = 'AIChat_View'
  );
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [RolePermissions] WHERE [FeatureKey] = 'AIChat_View';");
        }
    }
}
