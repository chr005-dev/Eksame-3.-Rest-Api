using Rest_Api.Model;
using Rest_Api.Repo;
using Microsoft.EntityFrameworkCore;
namespace ParkingSpaceXUnitTest
{
    public class UnitTest1

    {
        private bool useDatabase = false;
        private IParkingRepository _repo;

        public UnitTest1()
        {
            if (useDatabase)
            {
                var options = new DbContextOptionsBuilder<AppDbContext>();
                options.UseSqlServer(" ");
                // connection string goes here
                AppDbContext _dbContext = new(options.Options);
                // clean database table
                _dbContext.Database.ExecuteSqlRaw(" ");
                _repo = new ParkingRepositoryDB(_dbContext);
            }
            else
            {
                _repo = new ParkingRepository();
            }
        }
        [Fact]
        public void GetByIDTest1()
        {


        }
        public void GetAllTest1()
        {
        }

        public void 
    }
}
