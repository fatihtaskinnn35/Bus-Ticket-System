using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication4.Models;

public class Trip
{
    public int Id { get; set; }

    public string TripNo { get; set; } = "";

    // Origin & Destination
    public int OriginId { get; set; }
    public Terminal Origin { get; set; } = default!;

    public int DestinationId { get; set; }
    public Terminal Destination { get; set; } = default!;

    // Yeni terminal alanları – foreign key tanımlı
    public int DepartureTerminalId { get; set; }
    public Terminal DepartureTerminal { get; set; } = default!;

    public int ArrivalTerminalId { get; set; }
    public Terminal ArrivalTerminal { get; set; } = default!;

    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }

    public DateTime Departure { get; set; }
    public DateTime Arrival { get; set; }

    public decimal Price { get; set; }
    public TimeSpan? Duration { get; set; }

    // 🎯 Koltuklar için navigation property (TEK TANE)
    public ICollection<Seat> Seats { get; set; } = new List<Seat>();

    // View’lar için ekstra özellikler (veritabanına gitmez)
    [NotMapped]
    public Terminal FromTerminal => DepartureTerminal;

    [NotMapped]
    public Terminal ToTerminal => ArrivalTerminal;

    [NotMapped]
    public DateTime DepartureDate => Departure.Date;
}
