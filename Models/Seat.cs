using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication4.Models
{
    public class Seat
    {
        public int Id { get; set; }

        [Required]
        public int TripId { get; set; }
        public Trip Trip { get; set; } = default!;  // sadece bu yeterli

        [Required]
        public int SeatNumber { get; set; }

        [Required]
        public bool IsBooked { get; set; } = false;
        public string? Gender { get; set; }
    }
}
