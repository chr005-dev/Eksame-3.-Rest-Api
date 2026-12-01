using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rest_Api.Migrations
{
    /// <inheritdoc />
    public partial class RenameLastSeenAtToLastSensorLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastSeenAt",
                table: "ParkingSpaces");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastSensorLog",
                table: "ParkingSpaces",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastSensorLog",
                table: "ParkingSpaces");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastSeenAt",
                table: "ParkingSpaces",
                type: "datetimeoffset",
                nullable: true);
        }
    }
}
