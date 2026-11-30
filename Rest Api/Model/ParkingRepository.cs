namespace Rest_Api.Model
{

    
        public class ParkingRepository : IParkingRepository
        {
        private readonly List<ParkingSpace> _parkingSpaces = new()
        {
       new ParkingSpace
{
         Id = 1,
        IsOccupied = false,
        LastSensorLog = new DateTime(2026, 11, 26, 10, 30, 0, DateTimeKind.Utc) },
            new ParkingSpace { Id = 2, IsOccupied = true, LastSensorLog = DateTime.UtcNow },
            new ParkingSpace { Id = 3, IsOccupied = false, LastSensorLog = DateTime.UtcNow }
            };






            public IEnumerable<ParkingSpace> GetAll()
            {
                return _parkingSpaces;
            }

            public ParkingSpace? GetByID(int id)
            {
                return _parkingSpaces.FirstOrDefault(p => p.Id == id);
            }

            public ParkingSpace? RegisterStatus(int id, bool isOccupied)
            {
                var parkingSpace = GetByID(id);

                if (parkingSpace == null)
                {
                    return null;
                }

                parkingSpace.IsOccupied = isOccupied;
                parkingSpace.LastSensorLog = DateTime.UtcNow;

                return parkingSpace;
            }

           /* public IEnumerable<ParkingStatusChange> GetHistory(int id)
            {
                throw new NotImplementedException();
            } */
        }
    }