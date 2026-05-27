using System;
using System.Linq;
using WebApplication4.Models;

namespace WebApplication4.Data
{
    public static class DummyData
    {
        public static void Seed(ApplicationDbContext context)
        {
            // Orijinal seed 
            if (!context.Terminals.Any())
            {
                var terminals = new[]
                {
                    new Terminal { Code = "IST", Name = "Esenler Otogarı", City = "İstanbul" },
                    new Terminal { Code = "ANK", Name = "AŞTİ", City = "Ankara" },
                    new Terminal { Code = "IZM", Name = "İzmir Otogarı", City = "İzmir" }
                };
                context.Terminals.AddRange(terminals);
                context.SaveChanges();
            }

            if (!context.Trips.Any())
            {
                var ist = context.Terminals.First(t => t.Code == "IST");
                var ank = context.Terminals.First(t => t.Code == "ANK");
                var izm = context.Terminals.First(t => t.Code == "IZM");

                var trips = new[]
                {
                    new Trip
                    {
                        TripNo = "BO-213",
                        Origin = ist,
                        Destination = ank,
                        Departure = DateTime.Now.AddHours(2),
                        Arrival = DateTime.Now.AddHours(8),
                        Price = 350
                    },
                    new Trip
                    {
                        TripNo = "BO-512",
                        Origin = ank,
                        Destination = izm,
                        Departure = DateTime.Now.AddHours(5),
                        Arrival = DateTime.Now.AddHours(12),
                        Price = 420
                    }
                };
                context.Trips.AddRange(trips);
                context.SaveChanges();
            }
        }

        
        public static void UpdateDummyData(ApplicationDbContext context)
        {
            // Terminal ekleme
            var bandirma = context.Terminals.FirstOrDefault(t => t.Code == "BAN");
            if (bandirma == null)
            {
                bandirma = new Terminal { Code = "BAN", Name = "Bandırma Otogarı", City = "Balıkesir" };
                context.Terminals.Add(bandirma);
                context.SaveChanges();
            }

            var samandira = context.Terminals.FirstOrDefault(t => t.Code == "SAM");
            if (samandira == null)
            {
                samandira = new Terminal { Code = "SAM", Name = "Samandıra Otogarı", City = "İstanbul" };
                context.Terminals.Add(samandira);
                context.SaveChanges();
            }

            // Sefer ekleme
            if (!context.Trips.Any(t => t.TripNo == "TR-501"))
            {
                context.Trips.Add(new Trip
                {
                    TripNo = "TR-501",
                    OriginId = bandirma.Id,
                    DestinationId = samandira.Id,
                    Departure = DateTime.Now.Date.AddHours(9),   // 09:00
                    Arrival = DateTime.Now.Date.AddHours(12),   // 12:00
                    Price = 250
                });
            }

            if (!context.Trips.Any(t => t.TripNo == "TR-502"))
            {
                context.Trips.Add(new Trip
                {
                    TripNo = "TR-502",
                    OriginId = samandira.Id,
                    DestinationId = bandirma.Id,
                    Departure = DateTime.Now.Date.AddHours(15),  // 15:00
                    Arrival = DateTime.Now.Date.AddHours(18),   // 18:00
                    Price = 250
                });
            }

            context.SaveChanges();
        }
    }
}
