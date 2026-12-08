using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Rest_Api.Model;

namespace Rest_Api.Repo
{
    public class ParkingRepositoryDB : IParkingRepository
    {
        private readonly AppDbContext _context;

        public ParkingRepositoryDB(AppDbContext context)
        {
            _context = context;
        }

        public ParkingSpace? GetByID(int id)
        {
            return _context.ParkingSpaces.Find(id);
        }

        public IEnumerable<ParkingSpace> GetAll()
        {
            return _context.ParkingSpaces.ToList();
        }

        public ParkingSpace? RegisterStatus(int id, bool isOccupied)
        {
            var parkingSpace = GetByID(id);

            if (parkingSpace == null)
            {
                return null;
            }

            var registeredAt = DateTime.UtcNow;
            parkingSpace.LastSensorLog = registeredAt;

            if (parkingSpace.IsOccupied != isOccupied)
            {
                _context.ParkingStatusChanges.Add(new ParkingStatusChange
                {
                    ParkingSpaceId = parkingSpace.Id,
                    IsOccupied = isOccupied,
                    Timestamp = registeredAt
                });

                parkingSpace.IsOccupied = isOccupied;
            }
            _context.SaveChanges();

            return parkingSpace;
        }

        public IEnumerable<ParkingStatusChange> GetHistory(int? id, DateTime? startDate, DateTime? endDate)
        {
            var history = _context.ParkingStatusChanges.AsQueryable();
            if (id != null)
            {
                history = history.Where(p => p.ParkingSpaceId == id);
            }
            if (startDate != null)
            {
                history = history.Where(p => p.Timestamp >= startDate);
            }
            if (endDate != null)
            {
                history = history.Where(p => p.Timestamp <= endDate);
            }
            return history.ToList();
        }

        public ParkingSpace? Create(ParkingSpaceType type, int spaceNumber)
        {
            var parkingSpace = new ParkingSpace { Type = type, SpaceNumber = spaceNumber };
            var entry = _context.ParkingSpaces.Add(parkingSpace);

            try
            {
                _context.SaveChanges();
                return parkingSpace;
            }
            catch (DbUpdateException exception) when (
                exception.InnerException is SqlException { Number: 2601 } sqlException &&
                sqlException.Message.Contains("IX_ParkingSpaces_SpaceNumber", StringComparison.Ordinal))
            {
                entry.State = EntityState.Detached;
                return null;
            }
        }

    }
}
