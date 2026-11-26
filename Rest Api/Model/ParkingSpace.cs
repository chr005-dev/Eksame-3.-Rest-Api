namespace Rest_Api.Model
{
    public class ParkingSpace
    {
        public int Id { get; set; }
        public bool? IsOccupied { get; set; }
        public DateTimeOffset? LastSeenAt { get; set; }



    }
}

