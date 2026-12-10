using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations;

/// <summary>
/// Additive-only history tables for company mappings, memberships, and role permissions.
/// Existing current-state tables are intentionally not changed, updated, or deleted.
/// </summary>
public partial class AddAppendOnlyAccessHistorySafe : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UserCompanyMembershipEvents",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                EventType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                IsApproved = table.Column<bool>(type: "bit", nullable: false),
                MappingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Confidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ActorUserId = table.Column<int>(type: "int", nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserCompanyMembershipEvents", x => x.Id);
                table.ForeignKey("FK_UserCompanyMembershipEvents_Users_UserId", x => x.UserId, "Users", "Id");
                table.ForeignKey("FK_UserCompanyMembershipEvents_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_UserCompanyMembershipEvents_Users_ActorUserId", x => x.ActorUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "CompanyDepartmentMappingHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                DepartmentId = table.Column<int>(type: "int", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: true),
                PreviousCompanyId = table.Column<int>(type: "int", nullable: true),
                MappingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Confidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ActorUserId = table.Column<int>(type: "int", nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyDepartmentMappingHistory", x => x.Id);
                table.ForeignKey("FK_CompanyDepartmentMappingHistory_Departments_DepartmentId", x => x.DepartmentId, "Departments", "Id");
                table.ForeignKey("FK_CompanyDepartmentMappingHistory_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyDepartmentMappingHistory_Companies_PreviousCompanyId", x => x.PreviousCompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyDepartmentMappingHistory_Users_ActorUserId", x => x.ActorUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "CompanyLocationMappingHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                LocationId = table.Column<int>(type: "int", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: true),
                PreviousCompanyId = table.Column<int>(type: "int", nullable: true),
                MappingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Confidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ActorUserId = table.Column<int>(type: "int", nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyLocationMappingHistory", x => x.Id);
                table.ForeignKey("FK_CompanyLocationMappingHistory_Locations_LocationId", x => x.LocationId, "Locations", "Id");
                table.ForeignKey("FK_CompanyLocationMappingHistory_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyLocationMappingHistory_Companies_PreviousCompanyId", x => x.PreviousCompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyLocationMappingHistory_Users_ActorUserId", x => x.ActorUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "ProjectCompanyMappingHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                ProjectId = table.Column<int>(type: "int", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: true),
                PreviousCompanyId = table.Column<int>(type: "int", nullable: true),
                MappingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Confidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ActorUserId = table.Column<int>(type: "int", nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProjectCompanyMappingHistory", x => x.Id);
                table.ForeignKey("FK_ProjectCompanyMappingHistory_Projects_ProjectId", x => x.ProjectId, "Projects", "Id");
                table.ForeignKey("FK_ProjectCompanyMappingHistory_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_ProjectCompanyMappingHistory_Companies_PreviousCompanyId", x => x.PreviousCompanyId, "Companies", "Id");
                table.ForeignKey("FK_ProjectCompanyMappingHistory_Users_ActorUserId", x => x.ActorUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "RolePermissionHistory",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                RoleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                FeatureKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                IsAllowed = table.Column<bool>(type: "bit", nullable: false),
                ChangeType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                ActorUserId = table.Column<int>(type: "int", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                IpAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RolePermissionHistory", x => x.Id);
                table.ForeignKey("FK_RolePermissionHistory_Users_ActorUserId", x => x.ActorUserId, "Users", "Id");
            });

        migrationBuilder.CreateIndex("IX_UserCompanyMembershipEvents_UserId_CompanyId_Id", "UserCompanyMembershipEvents", new[] { "UserId", "CompanyId", "Id" });
        migrationBuilder.CreateIndex("IX_CompanyDepartmentMappingHistory_DepartmentId_Id", "CompanyDepartmentMappingHistory", new[] { "DepartmentId", "Id" });
        migrationBuilder.CreateIndex("IX_CompanyLocationMappingHistory_LocationId_Id", "CompanyLocationMappingHistory", new[] { "LocationId", "Id" });
        migrationBuilder.CreateIndex("IX_ProjectCompanyMappingHistory_ProjectId_Id", "ProjectCompanyMappingHistory", new[] { "ProjectId", "Id" });
        migrationBuilder.CreateIndex("IX_RolePermissionHistory_RoleName_FeatureKey_Id", "RolePermissionHistory", new[] { "RoleName", "FeatureKey", "Id" });
    }

    // Intentionally non-destructive. Rollback never drops history tables or records.
    protected override void Down(MigrationBuilder migrationBuilder) { }
}
