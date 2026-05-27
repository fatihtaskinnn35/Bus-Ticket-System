using Microsoft.AspNetCore.Identity;

namespace WebApplication4.Models
{
    public class UserTrip
    {
        public int Id { get; set; }

        public string UserId { get; set; } = default!;
        public int TripId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navs
        public IdentityUser? User { get; set; }
        public Trip? Trip { get; set; }   // 👈 Dikkat: Trips (senin entity adın)
    }
}
