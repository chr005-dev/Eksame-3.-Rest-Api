using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rest_Api.Model;
using Rest_Api.Repo;

namespace ParkingSpaceXUnitTest;

public class ParkingRepositoryDBTests
{
    [Theory]
    [InlineData(false, true, 1)]
    [InlineData(true, false, 1)]
    [InlineData(false, false, 0)]
    [InlineData(true, true, 0)]
    public void RegisterStatusPersistsSensorLogAndOnlyRecordsTransitions(
        bool initialStatus, bool reportedStatus, int expectedHistoryCount)
    {
        var options = CreateInMemoryOptions();
        using (var context = new AppDbContext(options))
        {
            context.ParkingSpaces.Add(new ParkingSpace { Id = 1, IsOccupied = initialStatus });
            context.SaveChanges();
        }

        var firstReport = RegisterAndVerifyTimestamp(options, reportedStatus);
        var secondReport = RegisterAndVerifyTimestamp(options, reportedStatus);
        Assert.True(secondReport >= firstReport);

        using var verification = new AppDbContext(options);
        var history = verification.ParkingStatusChanges.ToList();
        Assert.Equal(expectedHistoryCount, history.Count);
        if (expectedHistoryCount == 1)
        {
            var change = Assert.Single(history);
            Assert.Equal(1, change.ParkingSpaceId);
            Assert.Equal(reportedStatus, change.IsOccupied);
            Assert.Equal(firstReport, change.Timestamp);
        }
    }

    [Fact]
    public void RegisterStatusDoesNotCreateRowsForAnUnknownSpace()
    {
        using var context = new AppDbContext(CreateInMemoryOptions());

        Assert.Null(new ParkingRepositoryDB(context).RegisterStatus(1, true));
        Assert.Empty(context.ParkingSpaces);
        Assert.Empty(context.ParkingStatusChanges);
    }

    [Fact]
    public void DeleteRemovesOnlyTheSelectedSpaceAndItsHistory()
    {
        using var context = new AppDbContext(CreateInMemoryOptions());
        var repository = new ParkingRepositoryDB(context);
        var removed = repository.Create(ParkingSpaceType.Normal, 42)!;
        var kept = repository.Create(ParkingSpaceType.El, 8)!;
        repository.RegisterStatus(removed.Id, true);
        repository.RegisterStatus(removed.Id, false);
        repository.RegisterStatus(kept.Id, true);

        Assert.True(repository.Delete(removed.Id));

        Assert.Null(repository.GetByID(removed.Id));
        Assert.Equal(kept.Id, Assert.Single(repository.GetAll()).Id);
        Assert.Null(repository.RegisterStatus(removed.Id, false));
        Assert.False(repository.Delete(removed.Id));
        Assert.Empty(repository.GetHistory(removed.Id, null, null));
        Assert.Single(repository.GetHistory(kept.Id, null, null));
        var replacement = repository.Create(ParkingSpaceType.Handicappet, 42)!;
        Assert.NotEqual(removed.Id, replacement.Id);
        Assert.Empty(repository.GetHistory(replacement.Id, null, null));
    }

    [Fact]
    public void SqlServerParkingSpaceQueryUsesExistingLastSensorLogColumn()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options;
        using var context = new AppDbContext(options);

        var sql = context.ParkingSpaces.Where(space => space.Id == 1).ToQueryString();

        Assert.Contains("[LastSensorLog]", sql);
        Assert.DoesNotContain("[LastSeenAt]", sql);
    }

    [Fact]
    public void SqlServerModelMatchesMigrationSnapshot()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options);

        Assert.False(context.Database.HasPendingModelChanges());
    }

    [Fact]
    public void CascadeDeleteMigrationRemovesPreviouslyDeletedSpacesAfterEnablingCascade()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options);
        var sql = context.GetService<IMigrator>().GenerateScript(
            fromMigration: "SoftDeleteParkingSpace", toMigration: "CascadeDeleteParkingStatusChanges");

        var cascade = sql.IndexOf("REFERENCES [ParkingSpaces] ([Id]) ON DELETE CASCADE", StringComparison.Ordinal);
        var delete = sql.IndexOf("DELETE FROM [ParkingSpaces] WHERE [IsDeleted] = 1", StringComparison.Ordinal);
        Assert.True(cascade >= 0 && delete > cascade);
    }

    [Fact]
    public void ParkingTypeMigrationDefaultsExistingSpacesToNormal()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options);
        var sql = context.GetService<IMigrator>().GenerateScript(
            fromMigration: "20261130095436_RenameLastSeenAtToLastSensorLog",
            toMigration: "20261204090536_AddParkingSpaceType");

        Assert.Contains($"[Type] int NOT NULL DEFAULT {(int)ParkingSpaceType.Normal}", sql);
    }

    [Theory]
    [InlineData(ParkingSpaceType.Normal, 0)]
    [InlineData(ParkingSpaceType.El, 1)]
    [InlineData(ParkingSpaceType.Handicappet, 2)]
    public void SqlServerStoresParkingTypeAsAnInteger(ParkingSpaceType type, int expected)
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options);
        var property = context.Model.FindEntityType(typeof(ParkingSpace))!.FindProperty(nameof(ParkingSpace.Type))!;
        var converter = property.GetRelationalTypeMapping().Converter!;

        Assert.Equal(expected, converter.ConvertToProvider(type));
        Assert.Equal(type, converter.ConvertFromProvider(expected));
    }

    [Theory]
    [InlineData(true, DateTimeKind.Utc)]
    [InlineData(true, DateTimeKind.Unspecified)]
    [InlineData(true, DateTimeKind.Local)]
    [InlineData(false, DateTimeKind.Utc)]
    [InlineData(false, DateTimeKind.Unspecified)]
    [InlineData(false, DateTimeKind.Local)]
    public void SqlServerTimestampMappingWritesAndReadsUtc(bool useSensorLog, DateTimeKind kind)
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options);
        var entityType = useSensorLog ? typeof(ParkingSpace) : typeof(ParkingStatusChange);
        var propertyName = useSensorLog ? nameof(ParkingSpace.LastSensorLog) : nameof(ParkingStatusChange.Timestamp);
        var mapping = context.Model.FindEntityType(entityType)!.FindProperty(propertyName)!.GetRelationalTypeMapping();
        var value = new DateTime(2026, 6, 1, 12, 30, 45, kind);
        var expected = kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);

        using var command = new SqlCommand();
        var parameter = Assert.IsType<SqlParameter>(mapping.CreateParameter(command, "@timestamp", value, useSensorLog));
        Assert.Equal(SqlDbType.DateTime2, parameter.SqlDbType);
        var written = Assert.IsType<DateTime>(parameter.Value);
        Assert.Equal(expected, written);
        Assert.Equal(DateTimeKind.Utc, written.Kind);

        using var table = new DataTable();
        table.Columns.Add("Timestamp", typeof(DateTime));
        table.Rows.Add(DateTime.SpecifyKind(written, DateTimeKind.Unspecified));
        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());
        var providerValue = Assert.IsType<DateTime>(mapping.GetDataReaderMethod().Invoke(reader, [0]));
        var restored = Assert.IsType<DateTime>(mapping.Converter!.ConvertFromProvider(providerValue));
        Assert.Equal(expected, restored);
        Assert.Equal(DateTimeKind.Utc, restored.Kind);
    }

    [Fact]
    public void SqlServerSensorLogMappingPreservesNull()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer().Options);
        var property = context.Model.FindEntityType(typeof(ParkingSpace))!.FindProperty(nameof(ParkingSpace.LastSensorLog))!;
        var mapping = property.GetRelationalTypeMapping();

        using var command = new SqlCommand();
        var parameter = Assert.IsType<SqlParameter>(mapping.CreateParameter(command, "@timestamp", null, property.IsNullable));

        Assert.True(parameter.IsNullable);
        Assert.Equal(SqlDbType.DateTime2, parameter.SqlDbType);
        Assert.Equal(DBNull.Value, parameter.Value);
        Assert.Null(mapping.Converter!.ConvertFromProvider(null));
    }

    private static DbContextOptions<AppDbContext> CreateInMemoryOptions() =>
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;

    private static DateTime RegisterAndVerifyTimestamp(DbContextOptions<AppDbContext> options, bool reportedStatus)
    {
        var before = DateTime.UtcNow;
        using (var context = new AppDbContext(options))
        {
            var result = new ParkingRepositoryDB(context).RegisterStatus(1, reportedStatus);
            Assert.NotNull(result);
            Assert.Equal(reportedStatus, result.IsOccupied);
            Assert.NotNull(result.LastSensorLog);
            Assert.InRange(result.LastSensorLog.Value, before, DateTime.UtcNow);
        }

        using var verification = new AppDbContext(options);
        var persisted = Assert.Single(verification.ParkingSpaces);
        Assert.Equal(reportedStatus, persisted.IsOccupied);
        Assert.NotNull(persisted.LastSensorLog);
        Assert.InRange(persisted.LastSensorLog.Value, before, DateTime.UtcNow);
        return persisted.LastSensorLog.Value;
    }
}
