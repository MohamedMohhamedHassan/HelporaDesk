using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationToAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "Notifications",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "ActivityLogs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_LocationId",
                table: "Notifications",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_LocationId",
                table: "ActivityLogs",
                column: "LocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_ActivityLogs_Locations_LocationId",
                table: "ActivityLogs",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Locations_LocationId",
                table: "Notifications",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActivityLogs_Locations_LocationId",
                table: "ActivityLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Locations_LocationId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_LocationId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_ActivityLogs_LocationId",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "ActivityLogs");
        }
    }
}
