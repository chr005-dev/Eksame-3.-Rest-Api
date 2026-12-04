using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rest_Api.Migrations
{
    /// <inheritdoc />
    public partial class AddParkingSpaceType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "ParkingSpaces",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Type",
                table: "ParkingSpaces");
        }
    }
}
