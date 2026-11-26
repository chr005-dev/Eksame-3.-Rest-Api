namespace Rest_Api.Model
{
    public interface IParkingRepository
    {

        ParkingSpace? GetByID(int id);

        IEnumerable<ParkingSpace> GetAll();

       // IEnumerable<ParkingSpace> GetHistory(int id);

        ParkingSpace? RegisterStatus(int id, bool isOccupied);
    }
}
