namespace Rest_Api.Model
{

    
        public class ParkingRepository : IParkingRepository
        {

        private int _idNext = 4;
        private readonly List<ParkingSpace> _parkingSpaces = new()
        {
            new ParkingSpace
            {
                Id = 1,
                SpaceNumber = 1,
                IsOccupied = false,
                LastSensorLog = new DateTime(2026, 11, 26, 10, 30, 0, DateTimeKind.Utc)
            },
            new ParkingSpace { Id = 2, SpaceNumber = 2, IsOccupied = true, LastSensorLog = DateTime.UtcNow },
            new ParkingSpace { Id = 3, SpaceNumber = 3, IsOccupied = false, LastSensorLog = DateTime.UtcNow }
        };

        private readonly List<ParkingStatusChange> _parkingStatusChanges = new();

        






        public IEnumerable<ParkingSpace> GetAll()
        {
            lock (_parkingSpaces)
            {
                return _parkingSpaces.ToArray();
            }
        }

        public ParkingSpace? GetByID(int id)
        {
            lock (_parkingSpaces)
            {
                return _parkingSpaces.FirstOrDefault(p => p.Id == id);
            }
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

           public IEnumerable<ParkingStatusChange> GetHistory(int? id, DateTime? startDate, DateTime? endDate)
        {
            if (startDate > endDate && startDate != null && endDate != null)
            {
                throw new ArgumentException("Start dato kan ikke være større end end dato.");

            }
            IEnumerable<ParkingStatusChange> history = _parkingStatusChanges.AsReadOnly();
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
            return history;

        }

        public ParkingSpace? Create(ParkingSpaceType type, int spaceNumber)
        {
            lock (_parkingSpaces)
            {
                if (_parkingSpaces.Any(space => space.SpaceNumber == spaceNumber))
                {
                    return null;
                }

                var parkingSpace = new ParkingSpace { Id = _idNext++, Type = type, SpaceNumber = spaceNumber };
                _parkingSpaces.Add(parkingSpace);
                return parkingSpace;
            }
        }
    }
    }
