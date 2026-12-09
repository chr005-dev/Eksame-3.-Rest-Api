using Rest_Api.Model;
using Rest_Api.Repo;
using Microsoft.EntityFrameworkCore;
using Xunit;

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
            // Arrange
            int id = 1;

            // Act
            var result = _repo.GetByID(id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(id, result.Id);
            Assert.False(result.IsOccupied);
        }

        [Fact]
        public void GetByIDTest2()
        {
            // Arrange
            int id = 99;

            // Act
            var result = _repo.GetByID(id);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void GetAllTest1()
        {
            // Act
            var result = _repo.GetAll();

            // Assert
            Assert.Equal(3, result.Count());
        }

        [Fact]
        public void CreateAssignsDistinctIdsAndKeepsTheSelectedType()
        {
            var electricSpace = _repo.Create(ParkingSpaceType.El, 42);
            var accessibleSpace = _repo.Create(ParkingSpaceType.Handicappet, 43);

            Assert.NotNull(electricSpace);
            Assert.NotNull(accessibleSpace);
            Assert.NotEqual(electricSpace.Id, accessibleSpace.Id);
            Assert.Equal(ParkingSpaceType.El, _repo.GetByID(electricSpace.Id)?.Type);
            Assert.Equal(ParkingSpaceType.Handicappet, _repo.GetByID(accessibleSpace.Id)?.Type);
            Assert.Equal(5, _repo.GetAll().Select(space => space.Id).Distinct().Count());
        }

        [Fact]
        public void UpdateStatusTest1()
        {
            // Arrange
            int id = 1;

            // Act
            var result = _repo.RegisterStatus(id, true);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.IsOccupied);
        }

        [Fact]
        public void UpdateStatusTest2()
        {
            // Arrange
            int id = 2;

            // Act
            var result = _repo.RegisterStatus(id, false);

            // Assert
            Assert.NotNull(result);
            Assert.False(result.IsOccupied);
        }

        [Fact]
        public void UpdateStatusTest3()
        {
            // Arrange
            int id = 99;

            // Act
            var result = _repo.RegisterStatus(id, true);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void UpdateStatusTest4()
        {
            // Arrange
            int id = 1;
            DateTime before = DateTime.UtcNow;

            // Act
            var result = _repo.RegisterStatus(id, true);

            DateTime after = DateTime.UtcNow;

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.LastSensorLog);
            Assert.InRange(result.LastSensorLog.Value, before, after);
        }

        [Fact]
        public void UpdateStatusTest5()
        {
            // Arrange
            int id = 1;

            // Act
            _repo.RegisterStatus(id, true);
            var result = _repo.GetByID(id);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.IsOccupied);
        }

        [Fact]
        public void UpdateStatusTest6()
        {
            // Arrange
            int id = 1;
            DateTime before = DateTime.UtcNow;

            // Act
            var result = _repo.RegisterStatus(id, false);
            DateTime after = DateTime.UtcNow;

            // Assert
            Assert.NotNull(result);
            Assert.False(result.IsOccupied);
            Assert.NotNull(result.LastSensorLog);
            Assert.InRange(result.LastSensorLog.Value, before, after);
        }

        [Fact]
        public void HistoryContainsOnlyStatusChangesForTheRequestedSpace()
        {
            var space = _repo.Create(ParkingSpaceType.Normal, 42)!;
            _repo.RegisterStatus(space.Id, true);
            _repo.RegisterStatus(space.Id, true);
            _repo.RegisterStatus(1, true);
            _repo.RegisterStatus(space.Id, false);

            Assert.Collection(_repo.GetHistory(space.Id, null, null),
                change => Assert.True(change.IsOccupied),
                change => Assert.False(change.IsOccupied));
        }
    }
}
