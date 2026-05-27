using System;
using System.Collections.Generic;

namespace WebApplication4.Models
{
    public class TripDetailsViewModel
    {
        public int TripId { get; set; }

        public string TripNo { get; set; } = string.Empty;

        public string From { get; set; } = string.Empty;

        public string To { get; set; } = string.Empty;

        public DateTime Departure { get; set; }

        public DateTime Arrival { get; set; }

        public TimeSpan? Duration { get; set; }

        public decimal Price { get; set; }

        public int AvailableSeats { get; set; }

        // 👇 Eğer ileride koltuk listesi de göstermek istersen (ChooseSeat vs.)
        public List<Seat>? Seats { get; set; }

        // 👇 Eğer ileride Trip entity'sini de doğrudan kullanmak istersen
        public Trip? Trip { get; set; }
    }
}
