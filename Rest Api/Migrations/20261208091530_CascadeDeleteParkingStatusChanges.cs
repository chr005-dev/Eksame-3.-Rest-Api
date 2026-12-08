using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rest_Api.Migrations
{
    /// <inheritdoc />
    public partial class CascadeDeleteParkingStatusChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ParkingStatusChanges_ParkingSpaces_ParkingSpaceId",
                table: "ParkingStatusChanges");

            migrationBuilder.AddForeignKey(
                name: "FK_ParkingStatusChanges_ParkingSpaces_ParkingSpaceId",
                table: "ParkingStatusChanges",
                column: "ParkingSpaceId",
                principalTable: "ParkingSpaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Finish deleting spaces already hidden by the previous migration.
            migrationBuilder.Sql("EXEC(N'DELETE FROM [ParkingSpaces] WHERE [IsDeleted] = 1');");

            migrationBuilder.DropIndex(
                name: "IX_ParkingSpaces_SpaceNumber",
                table: "ParkingSpaces");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "ParkingSpaces");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSpaces_SpaceNumber",
                table: "ParkingSpaces",
                column: "SpaceNumber",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ParkingStatusChanges_ParkingSpaces_ParkingSpaceId",
                table: "ParkingStatusChanges");

            migrationBuilder.DropIndex(
                name: "IX_ParkingSpaces_SpaceNumber",
                table: "ParkingSpaces");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "ParkingSpaces",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSpaces_SpaceNumber",
                table: "ParkingSpaces",
                column: "SpaceNumber",
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_ParkingStatusChanges_ParkingSpaces_ParkingSpaceId",
                table: "ParkingStatusChanges",
                column: "ParkingSpaceId",
                principalTable: "ParkingSpaces",
                principalColumn: "Id");
        }
    }
}
