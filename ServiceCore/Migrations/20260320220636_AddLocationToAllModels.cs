using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationToAllModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "Projects",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "Problems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "Contracts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "ChangeRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_LocationId",
                table: "Projects",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Problems_LocationId",
                table: "Problems",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_LocationId",
                table: "Contracts",
                column: "LocationId");

            migrationBuilder.CreateIndex(
                name: "IX_ChangeRequests_LocationId",
                table: "ChangeRequests",
                column: "LocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChangeRequests_Locations_LocationId",
                table: "ChangeRequests",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Locations_LocationId",
                table: "Contracts",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Problems_Locations_LocationId",
                table: "Problems",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Locations_LocationId",
                table: "Projects",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChangeRequests_Locations_LocationId",
                table: "ChangeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Locations_LocationId",
                table: "Contracts");

            migrationBuilder.DropForeignKey(
                name: "FK_Problems_Locations_LocationId",
                table: "Problems");

            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Locations_LocationId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_LocationId",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Problems_LocationId",
                table: "Problems");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_LocationId",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_ChangeRequests_LocationId",
                table: "ChangeRequests");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "Problems");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "ChangeRequests");
        }
    }
}
