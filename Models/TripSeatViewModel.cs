using System;
using System.Collections.Generic;

namespace WebApplication4.Models
{
    public class TripSeatViewModel
    {
        public int TripId { get; set; }
        public string TripNo { get; set; }
        public string From { get; set; } = "";   // 👈 eksik olan burası
        public string To { get; set; } = "";
        public DateTime Departure { get; set; }
        public DateTime Arrival { get; set; }
        public List<Seat> Seats { get; set; }
        public Trip Trip { get; set; }
    }
}
