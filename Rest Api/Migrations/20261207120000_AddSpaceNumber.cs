using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rest_Api.Migrations
{
    public partial class AddSpaceNumber : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SpaceNumber",
                table: "ParkingSpaces",
                type: "int",
                nullable: true);

            migrationBuilder.Sql("EXEC(N'UPDATE [dbo].[ParkingSpaces] SET [SpaceNumber] = [Id]');");

            migrationBuilder.AlterColumn<int>(
                name: "SpaceNumber",
                table: "ParkingSpaces",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSpaces_SpaceNumber",
                table: "ParkingSpaces",
                column: "SpaceNumber",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ParkingSpaces_SpaceNumber",
                table: "ParkingSpaces");

            migrationBuilder.DropColumn(
                name: "SpaceNumber",
                table: "ParkingSpaces");
        }
    }
}
