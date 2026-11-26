using Microsoft.EntityFrameworkCore;

namespace Rest_Api.Repo
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Rest_Api.Model.ParkingStatusChange> ParkingStatusChanges { get; set; }
        public DbSet<Rest_Api.Model.ParkingSpace> ParkingSpaces { get; set; }
    }
}
