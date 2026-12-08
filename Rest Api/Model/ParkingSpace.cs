namespace Rest_Api.Model
{
    public class ParkingSpace
    {
        public int Id { get; set; }
        public int SpaceNumber { get; set; }
        public bool? IsOccupied { get; set; }
        public DateTime? LastSensorLog { get; set; }
        public ParkingSpaceType Type { get; set; } = ParkingSpaceType.Normal;
    }
}

