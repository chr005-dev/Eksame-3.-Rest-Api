using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rest_Api.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteParkingSpace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [ParkingSpaces] WHERE [IsDeleted] = 1)
                    THROW 50001, 'Cannot roll back while deleted parking spaces are retained.', 1;
                """);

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
    }
}
