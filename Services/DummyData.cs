using WebApplication4.Models;

namespace WebApplication4.Services
{
    public static class DummyData
    {
        // Terminaller (in-memory)
        public static readonly List<Terminal> Terminals = new()
        {
            new Terminal{ Id=1, Code="IST", Name="Esenler Otogarı", City="İstanbul" },
            new Terminal{ Id=2, Code="ANK", Name="AŞTİ",            City="Ankara"   },
            new Terminal{ Id=3, Code="IZM", Name="İzmir Otogarı",   City="İzmir"    }
        };

        // Seferler (in-memory)
        public static readonly List<Trip> Trips = new()
        {
            new Trip{
                Id=1, TripNo="BO-101",
                Origin=Terminals[0], Destination=Terminals[1],
                Departure=DateTime.Today.AddHours(9),
                Arrival  =DateTime.Today.AddHours(14),
                Price=499
            },
            new Trip{
                Id=2, TripNo="BO-203",
                Origin=Terminals[0], Destination=Terminals[2],
                Departure=DateTime.Today.AddHours(12),
                Arrival  =DateTime.Today.AddHours(17),
                Price=459
            },
            new Trip{
                Id=3, TripNo="BO-305",
                Origin=Terminals[1], Destination=Terminals[0],
                Departure=DateTime.Today.AddHours(18),
                Arrival  =DateTime.Today.AddHours(23),
                Price=529
            },
        };
    }
}

