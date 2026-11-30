using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rest_Api.Migrations
{
    /// <inheritdoc />
    public partial class LinkParkingStatusChangeToParkingSpace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ParkingStatusChanges_ParkingSpaceId",
                table: "ParkingStatusChanges",
                column: "ParkingSpaceId");

            migrationBuilder.AddForeignKey(
                name: "FK_ParkingStatusChanges_ParkingSpaces_ParkingSpaceId",
                table: "ParkingStatusChanges",
                column: "ParkingSpaceId",
                principalTable: "ParkingSpaces",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ParkingStatusChanges_ParkingSpaces_ParkingSpaceId",
                table: "ParkingStatusChanges");

            migrationBuilder.DropIndex(
                name: "IX_ParkingStatusChanges_ParkingSpaceId",
                table: "ParkingStatusChanges");
        }
    }
}
