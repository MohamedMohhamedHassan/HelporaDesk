using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations;

public partial class AddCompanyMappingFoundationSafe : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "CompanyId",
            table: "Projects",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Companies",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Companies", x => x.Id));

        migrationBuilder.CreateTable(
            name: "CompanyAccessControlStates",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                IsEnforcementEnabled = table.Column<bool>(type: "bit", nullable: false),
                ActivatedByUserId = table.Column<int>(type: "int", nullable: true),
                ActivatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                LastValidatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                LastValidationSummary = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyAccessControlStates", x => x.Id);
                table.ForeignKey("FK_CompanyAccessControlStates_Users_ActivatedByUserId", x => x.ActivatedByUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "CompanyDepartmentMappings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                DepartmentId = table.Column<int>(type: "int", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: true),
                SuggestedCompanyId = table.Column<int>(type: "int", nullable: true),
                MappingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Confidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReviewedByUserId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyDepartmentMappings", x => x.Id);
                table.ForeignKey("FK_CompanyDepartmentMappings_Departments_DepartmentId", x => x.DepartmentId, "Departments", "Id");
                table.ForeignKey("FK_CompanyDepartmentMappings_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyDepartmentMappings_Companies_SuggestedCompanyId", x => x.SuggestedCompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyDepartmentMappings_Users_ReviewedByUserId", x => x.ReviewedByUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "CompanyLocationMappings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                LocationId = table.Column<int>(type: "int", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: true),
                SuggestedCompanyId = table.Column<int>(type: "int", nullable: true),
                MappingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Confidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReviewedByUserId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyLocationMappings", x => x.Id);
                table.ForeignKey("FK_CompanyLocationMappings_Locations_LocationId", x => x.LocationId, "Locations", "Id");
                table.ForeignKey("FK_CompanyLocationMappings_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyLocationMappings_Companies_SuggestedCompanyId", x => x.SuggestedCompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyLocationMappings_Users_ReviewedByUserId", x => x.ReviewedByUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "UserCompanyMemberships",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                IsApproved = table.Column<bool>(type: "bit", nullable: false),
                MappingStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Confidence = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReviewedByUserId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserCompanyMemberships", x => x.Id);
                table.ForeignKey("FK_UserCompanyMemberships_Users_UserId", x => x.UserId, "Users", "Id");
                table.ForeignKey("FK_UserCompanyMemberships_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_UserCompanyMemberships_Users_ReviewedByUserId", x => x.ReviewedByUserId, "Users", "Id");
            });

        migrationBuilder.CreateTable(
            name: "CompanyMappingAudits",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                EntityType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                EntityId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: true),
                Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                PreviousValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                NewValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UserId = table.Column<int>(type: "int", nullable: true),
                IpAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyMappingAudits", x => x.Id);
                table.ForeignKey("FK_CompanyMappingAudits_Companies_CompanyId", x => x.CompanyId, "Companies", "Id");
                table.ForeignKey("FK_CompanyMappingAudits_Users_UserId", x => x.UserId, "Users", "Id");
            });

        migrationBuilder.CreateIndex("IX_Projects_CompanyId", "Projects", "CompanyId");
        migrationBuilder.CreateIndex("IX_Companies_Code", "Companies", "Code", unique: true);
        migrationBuilder.CreateIndex("IX_CompanyDepartmentMappings_DepartmentId", "CompanyDepartmentMappings", "DepartmentId", unique: true);
        migrationBuilder.CreateIndex("IX_CompanyLocationMappings_LocationId", "CompanyLocationMappings", "LocationId", unique: true);
        migrationBuilder.CreateIndex("IX_UserCompanyMemberships_UserId_CompanyId", "UserCompanyMemberships", new[] { "UserId", "CompanyId" }, unique: true);

        migrationBuilder.AddForeignKey("FK_Projects_Companies_CompanyId", "Projects", "CompanyId", "Companies", "Id");

        // Company master data and enforcement state are intentionally not seeded here.
        // Provisioning is an explicit administrative operation after schema review.
    }

    // Intentionally non-destructive: rollback never drops tables, columns, indexes, or records.
    protected override void Down(MigrationBuilder migrationBuilder) { }
}
