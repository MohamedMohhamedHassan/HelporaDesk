using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectTaskUpdatedAtAndReportPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Projects",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "ProjectTasks",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql(@"
DECLARE @Now datetime2 = SYSDATETIME();

IF COL_LENGTH('Projects', 'CreatedAt') IS NOT NULL
BEGIN
    UPDATE [Projects]
    SET [CreatedAt] = @Now
    WHERE [CreatedAt] IS NULL OR [CreatedAt] < '2000-01-01';
END

IF COL_LENGTH('ProjectTasks', 'CreatedAt') IS NOT NULL
BEGIN
    UPDATE [ProjectTasks]
    SET [CreatedAt] = @Now
    WHERE [CreatedAt] IS NULL OR [CreatedAt] < '2000-01-01';
END

INSERT INTO [RolePermissions] ([RoleName], [FeatureKey], [IsAllowed])
SELECT rp.[RoleName], 'Reports_ProjectTeamPerformance', rp.[IsAllowed]
FROM [RolePermissions] rp
WHERE rp.[FeatureKey] = 'Reports_TeamPerformance'
  AND NOT EXISTS (
      SELECT 1
      FROM [RolePermissions] existing
      WHERE existing.[RoleName] = rp.[RoleName]
        AND existing.[FeatureKey] = 'Reports_ProjectTeamPerformance'
  );
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM [RolePermissions] WHERE [FeatureKey] = 'Reports_ProjectTeamPerformance';");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "ProjectTasks");
        }
    }
}
