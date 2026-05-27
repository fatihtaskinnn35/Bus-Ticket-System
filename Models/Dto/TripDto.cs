using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication4.Models.Dto
{
    public class TripDto
    {
        [Required]
        public string TripNo { get; set; }

        [Required]
        public DateTime DepartureTime { get; set; }

        [Required]
        public DateTime ArrivalTime { get; set; }

        [Required]
        public decimal Price { get; set; }

        [Required]
        public int OriginId { get; set; }

        [Required]
        public int DestinationId { get; set; }
    }
}
