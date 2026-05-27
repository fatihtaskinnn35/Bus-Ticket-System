using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.AspNetCore.SignalR;
using WebApplication4.Data;
using WebApplication4.Models;
using WebApplication4.Logging;
using WebApplication4.Hubs;
using WebApplication4.Services; // 👈 QR Service için
using Hangfire;

namespace WebApplication4.Controllers
{
    [Authorize]
    public class TripsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<TripsController> _logger;
        private readonly ILogger _eventLogger;
        private readonly IMemoryCache _cache;
        private readonly SignalRLogger _signalRLogger;
        private readonly IHubContext<LoggingHub> _hubContext;
        private readonly QrCodeService _qrService; // 👈 yeni servis

        public TripsController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            ILogger<TripsController> logger,
            ILoggerFactory loggerFactory,
            IMemoryCache cache,
            SignalRLogger signalRLogger,
            IHubContext<LoggingHub> hubContext,
            QrCodeService qrService) // 👈 ctor’a eklendi
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
            _eventLogger = loggerFactory.CreateLogger("EventLogger");
            _cache = cache;
            _signalRLogger = signalRLogger;
            _hubContext = hubContext;
            _qrService = qrService;
        }

        // 🧭 Ana sayfa
        [HttpGet]
        public async Task<IActionResult> Index(int? fromId, int? toId, DateTime? date)
        {
            var user = await _userManager.GetUserAsync(User);
            var currentUser = user == null ? "Anonim" : $"{user.Email} (Id={user.Id})";

            _logger.LogInformation("👤 {User} Index sayfasını açtı", currentUser);

            if (!_cache.TryGetValue("terminals", out List<Terminal> terminals))
            {
                terminals = await _context.Terminals.AsNoTracking().OrderBy(t => t.Name).ToListAsync();
                _cache.Set("terminals", terminals, TimeSpan.FromHours(1));
                _logger.LogInformation("📥 Terminal listesi DB'den çekildi ve cache'e yazıldı");
            }

            ViewBag.Terminals = terminals;

            var userTickets = await _context.Tickets
                .Include(t => t.Trip).ThenInclude(tr => tr.Origin)
                .Include(t => t.Trip).ThenInclude(tr => tr.Destination)
                .Include(t => t.Seat)
                .Where(t => t.UserId == user.Id)
                .ToListAsync();

            var availableTrips = new List<Trip>();
            if (fromId.HasValue && toId.HasValue && fromId != toId)
            {
                var query = _context.Trips
                    .Include(t => t.Origin)
                    .Include(t => t.Destination)
                    .AsNoTracking()
                    .Where(t => t.OriginId == fromId && t.DestinationId == toId);

                if (date.HasValue)
                {
                    var d = date.Value.Date;
                    query = query.Where(t => t.Departure.Date == d);
                }

                availableTrips = await query.OrderBy(t => t.Departure).ToListAsync();
                _logger.LogInformation("🔍 {User} sefer aradı. FromId={From}, ToId={To}, Date={Date}",
                    currentUser, fromId, toId, date?.ToShortDateString());
            }

            var vm = new TripsPageViewModel
            {
                MyTickets = userTickets,
                AvailableTrips = availableTrips
            };

            return View(vm);
        }

        // 📄 Sefer detayları
        [HttpGet]
        public IActionResult Details(int id)
        {
            var trip = _context.Trips
                .Include(t => t.Origin)
                .Include(t => t.Destination)
                .AsNoTracking()
                .FirstOrDefault(t => t.Id == id);

            if (trip == null)
            {
                _logger.LogWarning("⚠️ Sefer bulunamadı. TripId={TripId}", id);
                _signalRLogger.SendLog("Anonim", $"Geçersiz sefer detayına erişim denemesi → TripId={id}", "Warning");
                TempData["BuyError"] = "Sefer bulunamadı!";
                return RedirectToAction("Index");
            }

            var totalTickets = _context.Tickets.Count(t => t.TripId == id);
            var availableSeats = 45 - totalTickets;

            return View(new TripDetailsViewModel
            {
                TripId = trip.Id,
                TripNo = trip.TripNo,
                From = $"{trip.Origin.City} ({trip.Origin.Name})",
                To = $"{trip.Destination.City} ({trip.Destination.Name})",
                Departure = trip.Departure,
                Arrival = trip.Arrival,
                Duration = trip.Duration,
                Price = trip.Price,
                AvailableSeats = availableSeats
            });
        }

        // 🪑 Koltuk seçme ekranı
        [HttpGet]
        public IActionResult ChooseSeat(int id)
        {
            var trip = _context.Trips
                .Include(t => t.Seats)
                .Include(t => t.Origin)
                .Include(t => t.Destination)
                .FirstOrDefault(t => t.Id == id);

            if (trip == null)
            {
                TempData["BuyError"] = "Sefer bulunamadı!";
                return RedirectToAction("Index");
            }

            var model = new TripSeatViewModel
            {
                TripId = trip.Id,
                TripNo = trip.TripNo,
                Departure = trip.Departure,
                Arrival = trip.Arrival,
                From = trip.Origin?.City,
                To = trip.Destination?.City,
                Trip = trip,
                Seats = trip.Seats.ToList()
            };

            return View(model);
        }

        // 🛒 Bilet satın alma
        [HttpPost]
        public async Task<IActionResult> Buy(int tripId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var trip = await _context.Trips.FirstOrDefaultAsync(t => t.Id == tripId);
            if (trip == null) return NotFound();

            var ticket = new Ticket
            {
                TripId = trip.Id,
                UserId = user.Id,
                PurchaseDate = DateTime.Now,
                
                QrCode = _qrService.GenerateQrCode($"TicketId={trip.Id};User={user.Id};Date={DateTime.Now}")
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            BackgroundJob.Enqueue(() =>
                Console.WriteLine($"📩 Bilet onayı gönderildi! TicketId={ticket.Id}, UserId={user.Id}"));

            TempData["BuySuccess"] = "Bilet başarıyla satın alındı 🎉";
            return RedirectToAction("Index");
        }

        // 🪑 Koltuk satın alma (gender seçimi ile)
        [HttpPost]
        public async Task<IActionResult> BuySeat(int tripId, int seatId, string gender)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction("Login", "Account");

            var seat = _context.Seats.FirstOrDefault(s => s.Id == seatId && s.TripId == tripId);
            if (seat == null || seat.IsBooked)
            {
                TempData["BuyError"] = "Bu koltuk dolu.";
                return RedirectToAction("ChooseSeat", new { id = tripId });
            }

            seat.IsBooked = true;
            seat.Gender = gender;

            var ticket = new Ticket
            {
                TripId = tripId,
                UserId = user.Id,
                PurchaseDate = DateTime.Now,
                SeatId = seatId,
                // ✅ Dinamik QR kod üret
                QrCode = _qrService.GenerateQrCode($"TicketId={tripId};SeatId={seatId};User={user.Id};Date={DateTime.Now}")
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            

            BackgroundJob.Enqueue(() =>
                Console.WriteLine($"📩 Bilet onayı gönderildi! TicketId={ticket.Id}, UserId={user.Id}, SeatId={seatId}"));

            TempData["BuySuccess"] = "Koltuk başarıyla alındı 🎉";
            return RedirectToAction("Index");
        }

        // ❌ Manuel bilet iptali
        public void CancelTicket(int ticketId)
        {
            var ticket = _context.Tickets
                .Include(t => t.Seat)
                .FirstOrDefault(t => t.Id == ticketId);

            if (ticket == null) return;

            if (ticket.Seat != null)
            {
                ticket.Seat.IsBooked = false;
                ticket.Seat.Gender = null;
                _context.Seats.Update(ticket.Seat);

                _hubContext.Clients.All.SendAsync("SeatUpdated", ticket.TripId, ticket.Seat.Id, false);
            }

            _context.Tickets.Remove(ticket);
            _context.SaveChanges();

            var log = new AppLog
            {
                UserId = ticket.UserId,
                Action = $"⏰ TicketId={ticket.Id} iptal edildi (manuel)",
                TimeStamp = DateTime.Now
            };
            _context.AppLogs.Add(log);
            _context.SaveChanges();

            _signalRLogger.SendLog(ticket.UserId, $"⏰ TicketId={ticket.Id} iptal edildi!", "Info");
            Console.WriteLine($"⏰ TicketId={ticket.Id} iptal edildi!");
        }
    }
}
