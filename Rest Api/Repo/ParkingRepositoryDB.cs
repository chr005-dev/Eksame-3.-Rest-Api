namespace Rest_Api.Repo
{
    public class ParkingRepositoryDB
    {
        private readonly AppDbContext _context;

        public ParkingRepositoryDB(AppDbContext context)
        {
            _context = context;
        }

    }
}
