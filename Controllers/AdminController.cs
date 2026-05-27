using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Controllers
{
    [Authorize(Roles = "Admin")] // 👑 sadece Admin erişebilir
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminController> _logger;

        public AdminController(ApplicationDbContext context, ILogger<AdminController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ===================== TRIP LIST =====================
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
        {
            var totalTrips = await _context.Trips.CountAsync();

            var trips = await _context.Trips
                .Include(t => t.Origin)
                .Include(t => t.Destination)
                .OrderByDescending(t => t.Departure)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var vm = new AdminTripPageViewModel
            {
                Trips = trips,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling(totalTrips / (double)pageSize)
            };

            return View(vm);
        }

        // ===================== TRIP CREATE =====================
        [HttpGet]
        public IActionResult CreateTrip()
        {
            LoadTerminals();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTrip([Bind("TripNo,OriginId,DestinationId,Departure,Arrival,Price")] Trip trip)
        {
            ModelState.Remove("Origin");
            ModelState.Remove("Destination");
            ModelState.Remove("DepartureTerminal");
            ModelState.Remove("ArrivalTerminal");
            ModelState.Remove("FromTerminal");
            ModelState.Remove("ToTerminal");

            if (!ModelState.IsValid)
            {
                LoadTerminals();
                return View(trip);
            }

            _context.Trips.Add(trip);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"🆕 {trip.TripNo} seferi eklendi!";
            return RedirectToAction(nameof(Index));
        }

        // ===================== TRIP EDIT =====================
        [HttpGet]
        public async Task<IActionResult> EditTrip(int id)
        {
            var trip = await _context.Trips
                .Include(t => t.Origin)
                .Include(t => t.Destination)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip == null) return NotFound();

            LoadTerminals();
            return View(trip);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTrip([Bind("Id,TripNo,OriginId,DestinationId,Departure,Arrival,Price")] Trip trip)
        {
            ModelState.Remove("Origin");
            ModelState.Remove("Destination");
            ModelState.Remove("DepartureTerminal");
            ModelState.Remove("ArrivalTerminal");
            ModelState.Remove("FromTerminal");
            ModelState.Remove("ToTerminal");

            if (!ModelState.IsValid)
            {
                LoadTerminals();
                return View(trip);
            }

            var existingTrip = await _context.Trips.FirstOrDefaultAsync(t => t.Id == trip.Id);
            if (existingTrip == null) return NotFound();

            existingTrip.TripNo = trip.TripNo;
            existingTrip.OriginId = trip.OriginId;
            existingTrip.DestinationId = trip.DestinationId;
            existingTrip.Departure = trip.Departure;
            existingTrip.Arrival = trip.Arrival;
            existingTrip.Price = trip.Price;

            _context.Update(existingTrip);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"✏️ {trip.TripNo} seferi güncellendi!";
            return RedirectToAction(nameof(Index));
        }

        // ===================== TRIP DELETE =====================
        [HttpGet]
        public async Task<IActionResult> DeleteTrip(int id)
        {
            var trip = await _context.Trips
                .Include(t => t.Origin)
                .Include(t => t.Destination)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (trip == null) return NotFound();

            return View(trip);
        }

        [HttpPost, ActionName("DeleteTrip")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTripConfirmed(int id)
        {
            var trip = await _context.Trips.FindAsync(id);
            if (trip == null) return NotFound();

            _context.Trips.Remove(trip);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"🗑️ {trip.TripNo} seferi silindi!";
            return RedirectToAction(nameof(Index));
        }

        // ===================== TICKET LIST =====================
        public async Task<IActionResult> Tickets(string? searchEmail)
        {
            var query = _context.Tickets
                .Include(t => t.User)
                .Include(t => t.Trip).ThenInclude(tr => tr.Origin)
                .Include(t => t.Trip).ThenInclude(tr => tr.Destination)
                .Include(t => t.Seat)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchEmail))
            {
                query = query.Where(t => t.User.Email.Contains(searchEmail));
            }

            var tickets = await query
                .OrderByDescending(t => t.PurchaseDate)
                .ToListAsync();

            ViewBag.SearchEmail = searchEmail;
            return View(tickets);
        }

        // ===================== TICKET DELETE =====================
        [HttpGet]
        public async Task<IActionResult> DeleteTicket(int id)
        {
            var ticket = await _context.Tickets
                .Include(t => t.User)
                .Include(t => t.Trip)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket == null) return NotFound();

            return View(ticket);
        }

        [HttpPost, ActionName("DeleteTicket")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTicketConfirmed(int id)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null) return NotFound();

            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"🗑️ Bilet silindi! (Id={id})";
            return RedirectToAction(nameof(Tickets));
        }

        // ===================== APP LOGS =====================
        public async Task<IActionResult> Logs(int page = 1, int pageSize = 20)
        {
            var totalLogs = await _context.AppLogs.CountAsync();

            var logs = await _context.AppLogs
                .OrderByDescending(l => l.TimeStamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalLogs / (double)pageSize);

            return View(logs);
        }

        // ===================== HELPERS =====================
        private void LoadTerminals()
        {
            ViewBag.Terminals = new SelectList(_context.Terminals, "Id", "Name");
        }
    }
}
