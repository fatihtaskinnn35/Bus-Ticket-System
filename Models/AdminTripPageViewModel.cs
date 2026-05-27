namespace WebApplication4.Models
{
    public class AdminTripPageViewModel
    {
        public IEnumerable<Trip> Trips { get; set; } = new List<Trip>();

        // 📄 Sayfalama bilgileri
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
    }
}
