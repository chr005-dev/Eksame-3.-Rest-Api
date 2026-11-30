namespace Rest_Api.Model
{
    public class ParkingStatusChange
    {
        public int Id { get; set; }
        public int ParkingSpaceId { get; set; }
        public bool? IsOccupied { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
