using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ServiceCore.Migrations
{
    /// <inheritdoc />
    public partial class AddSolutionLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationId",
                table: "Solutions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Solutions_LocationId",
                table: "Solutions",
                column: "LocationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Solutions_Locations_LocationId",
                table: "Solutions",
                column: "LocationId",
                principalTable: "Locations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Solutions_Locations_LocationId",
                table: "Solutions");

            migrationBuilder.DropIndex(
                name: "IX_Solutions_LocationId",
                table: "Solutions");

            migrationBuilder.DropColumn(
                name: "LocationId",
                table: "Solutions");
        }
    }
}
