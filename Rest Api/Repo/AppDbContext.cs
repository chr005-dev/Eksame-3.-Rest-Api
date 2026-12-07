using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Rest_Api.Model;

namespace Rest_Api.Repo
{
    public class AppDbContext : DbContext
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // SQL timestamps have no offset; interpret unspecified values as UTC.
            var utcTimestamp = new ValueConverter<DateTime, DateTime>(
                value => value.Kind == DateTimeKind.Local
                    ? value.ToUniversalTime()
                    : DateTime.SpecifyKind(value, DateTimeKind.Utc),
                value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

            modelBuilder.Entity<ParkingSpace>()
                .Property(space => space.LastSensorLog)
                .HasColumnName(nameof(ParkingSpace.LastSensorLog))
                .HasConversion(utcTimestamp);

            modelBuilder.Entity<ParkingSpace>()
                .HasIndex(space => space.SpaceNumber)
                .IsUnique();

            modelBuilder.Entity<ParkingStatusChange>()
                .Property(change => change.Timestamp)
                .HasConversion(utcTimestamp);

            modelBuilder.Entity<ParkingStatusChange>()
                .HasOne<ParkingSpace>()
                .WithMany()
                .HasForeignKey(change => change.ParkingSpaceId)
                .OnDelete(DeleteBehavior.NoAction);
        }
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Rest_Api.Model.ParkingStatusChange> ParkingStatusChanges { get; set; }
        public DbSet<Rest_Api.Model.ParkingSpace> ParkingSpaces { get; set; }
    }
}
