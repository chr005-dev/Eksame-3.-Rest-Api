namespace Rest_Api.Model
{
    public class ParkingStatusChange
    {
        public int id { get; set; }
        public int parkingSpaceId { get; set; }
        public bool? isOccupied { get; set; }
        public DateTime timestamp { get; set; }
    }
}
