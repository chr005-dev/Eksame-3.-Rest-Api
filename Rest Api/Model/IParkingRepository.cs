namespace Rest_Api.Model
{
    public interface IParkingRepository
    {

        ParkingSpace? GetByID(int id);

        IEnumerable<ParkingSpace> GetAll();

        IEnumerable<ParkingStatusChange> GetHistory(int? id, DateTime? startDate, DateTime? endDate);

        ParkingSpace? RegisterStatus(int id, bool isOccupied);

        ParkingSpace? Create(ParkingSpaceType type, int spaceNumber);

        bool Delete(int id);
    }
}
