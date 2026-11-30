using Microsoft.EntityFrameworkCore;
using Rest_Api.Model;

namespace Rest_Api.Repo
{
    public class AppDbContext : DbContext
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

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
