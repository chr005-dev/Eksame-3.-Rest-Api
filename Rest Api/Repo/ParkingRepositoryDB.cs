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

        public ParkingSpace? RegisterStatus(int id, bool IsOccupied)
        {
            var parkingSpace = GetByID(id);
            if (parkingSpace != null)
            {
                parkingSpace.IsOccupied = IsOccupied;
                _context.SaveChanges();
            }
            return parkingSpace;
        }

    }
}
