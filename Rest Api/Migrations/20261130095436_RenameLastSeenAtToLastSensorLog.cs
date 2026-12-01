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
            migrationBuilder.Sql("""
                IF COL_LENGTH(N'dbo.ParkingSpaces', N'LastSeenAt') IS NOT NULL
                    AND COL_LENGTH(N'dbo.ParkingSpaces', N'LastSensorLog') IS NULL
                BEGIN
                    EXEC(N'UPDATE [dbo].[ParkingSpaces]
                        SET [LastSeenAt] = SWITCHOFFSET([LastSeenAt], ''+00:00'')
                        WHERE [LastSeenAt] IS NOT NULL AND DATEPART(TZOFFSET, [LastSeenAt]) <> 0');
                    EXEC sys.sp_rename N'dbo.ParkingSpaces.LastSeenAt', N'LastSensorLog', N'COLUMN';
                    EXEC(N'ALTER TABLE [dbo].[ParkingSpaces] ALTER COLUMN [LastSensorLog] datetime2 NULL');
                END
                ELSE IF COL_LENGTH(N'dbo.ParkingSpaces', N'LastSeenAt') IS NOT NULL OR NOT EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID(N'dbo.ParkingSpaces', N'U')
                        AND name = N'LastSensorLog' AND system_type_id = TYPE_ID(N'datetime2')
                        AND scale = 7 AND is_nullable = 1)
                BEGIN
                    THROW 50001, N'Unexpected ParkingSpaces schema. Review timestamp columns before applying this migration.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The column may have existed before this migration, and original offsets cannot be restored.
            migrationBuilder.Sql("THROW 50002, N'This timestamp migration requires a reviewed manual rollback.', 1;");
        }
    }
}
