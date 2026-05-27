using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace WebApplication4.Models
{
    public class Ticket
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }
        public IdentityUser User { get; set; }

        [Required]
        public int TripId { get; set; }
        public Trip Trip { get; set; }
        public int? SeatNo { get; set; }

        [Required]
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        public int? SeatId { get; set; }
        public Seat Seat { get; set; }
        public string? QrCode { get; set; }
    }
}
