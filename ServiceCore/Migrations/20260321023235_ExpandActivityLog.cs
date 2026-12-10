using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations
{
    /// <inheritdoc />
    public partial class ExpandActivityLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssetId",
                table: "ActivityLogs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TicketId",
                table: "ActivityLogs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_AssetId",
                table: "ActivityLogs",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_TicketId",
                table: "ActivityLogs",
                column: "TicketId");

            migrationBuilder.AddForeignKey(
                name: "FK_ActivityLogs_Assets_AssetId",
                table: "ActivityLogs",
                column: "AssetId",
                principalTable: "Assets",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ActivityLogs_Tickets_TicketId",
                table: "ActivityLogs",
                column: "TicketId",
                principalTable: "Tickets",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActivityLogs_Assets_AssetId",
                table: "ActivityLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_ActivityLogs_Tickets_TicketId",
                table: "ActivityLogs");

            migrationBuilder.DropIndex(
                name: "IX_ActivityLogs_AssetId",
                table: "ActivityLogs");

            migrationBuilder.DropIndex(
                name: "IX_ActivityLogs_TicketId",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "AssetId",
                table: "ActivityLogs");

            migrationBuilder.DropColumn(
                name: "TicketId",
                table: "ActivityLogs");
        }
    }
}
