using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;
using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Controllers.Api
{
    [ApiController]
    [Route("api/tickets")]
    [AllowAnonymous] // test kolaylığı için herkese açık
    public class TicketsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IMemoryCache _cache;

        public TicketsApiController(ApplicationDbContext context, IMemoryCache cache)
        {
            _context = context;
            _cache = cache;
        }

        // ---- DTO'lar ----
        public record BuyTicketRequest(int TripId, int? SeatNo);
        public record TicketItemDto(
            int Id,
            DateTime PurchaseDate,
            int TripId,
            string TripNo,
            DateTime DepartureTime,
            DateTime ArrivalTime,
            decimal Price,
            int Origin,
            int Destination,
            int? SeatNo
        );

        private static TicketItemDto ToDto(Ticket t) =>
            new TicketItemDto(
                t.Id,
                t.PurchaseDate,
                t.TripId,
                t.Trip.TripNo,
                t.Trip.DepartureTime,
                t.Trip.ArrivalTime,
                t.Trip.Price,
                t.Trip.OriginId,
                t.Trip.DestinationId,
                t.SeatNo
            );

        // ---- POST /api/tickets/buy ----
        [HttpPost("buy")]
        public async Task<IActionResult> Buy([FromBody] BuyTicketRequest req)
        {
            if (req is null || req.TripId <= 0)
                return BadRequest(new { message = "Invalid payload" });

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                userId = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
                if (string.IsNullOrEmpty(userId))
                    return BadRequest(new { message = "No users found to attach ticket" });
            }

            var trip = await _context.Trips.FirstOrDefaultAsync(t => t.Id == req.TripId);
            if (trip is null)
                return NotFound(new { message = "Trip not found" });

            if (trip.DepartureTime <= DateTime.Now)
                return BadRequest(new { message = "Trip already departed" });

            // Koltuk kontrolü
            if (req.SeatNo.HasValue)
            {
                bool seatTaken = await _context.Tickets
                    .AnyAsync(x => x.TripId == req.TripId && x.SeatNo == req.SeatNo);
                if (seatTaken)
                    return Conflict(new { message = "Selected seat is already taken" });
            }

            var ticket = new Ticket
            {
                UserId = userId,
                TripId = req.TripId,
                PurchaseDate = DateTime.Now,
                SeatNo = req.SeatNo
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            await _context.Entry(ticket).Reference(t => t.Trip).LoadAsync();

            // Cache temizle → yeni bilet alındı
            _cache.Remove($"tickets_{userId}");

            return Ok(new
            {
                message = "Ticket purchased",
                ticket = ToDto(ticket)
            });
        }

        // ---- PUT /api/tickets/{id} ----
        public record UpdateTicketRequest(int? SeatNo);

        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateTicket(int id, [FromBody] UpdateTicketRequest req)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Trip)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket is null)
                return NotFound(new { message = "Ticket not found" });

            if (ticket.Trip.DepartureTime <= DateTime.Now)
                return BadRequest(new { message = "Cannot update after departure time" });

            if (req.SeatNo.HasValue)
            {
                bool seatTaken = await _context.Tickets
                    .AnyAsync(x => x.TripId == ticket.TripId && x.SeatNo == req.SeatNo && x.Id != id);

                if (seatTaken)
                    return Conflict(new { message = "Selected seat is already taken" });

                ticket.SeatNo = req.SeatNo;
            }

            await _context.SaveChangesAsync();

            // Cache temizle
            _cache.Remove($"tickets_{ticket.UserId}");

            return Ok(new { message = "Ticket updated", ticket = ToDto(ticket) });
        }

        // ---- GET /api/tickets/my ----
        [HttpGet("my")]
        public async Task<IActionResult> MyTickets()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                userId = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
                if (string.IsNullOrEmpty(userId))
                    return BadRequest(new { message = "No users found" });
            }

            string cacheKey = $"tickets_{userId}";

            if (!_cache.TryGetValue(cacheKey, out List<TicketItemDto> tickets))
            {
                tickets = await _context.Tickets
                    .Where(t => t.UserId == userId)
                    .OrderByDescending(t => t.PurchaseDate)
                    .Include(t => t.Trip)
                    .Select(t => ToDto(t))
                    .ToListAsync();

                _cache.Set(cacheKey, tickets, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
                });
            }

            return Ok(tickets);
        }

        // ---- GET /api/tickets/{id} ----
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                userId = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
                if (string.IsNullOrEmpty(userId))
                    return BadRequest(new { message = "No users found" });
            }

            string cacheKey = $"ticket_{id}_{userId}";

            if (!_cache.TryGetValue(cacheKey, out TicketItemDto ticketDto))
            {
                var ticket = await _context.Tickets
                    .Include(t => t.Trip)
                    .FirstOrDefaultAsync(t => t.Id == id);

                if (ticket is null)
                    return NotFound(new { message = "Ticket not found" });

                if (ticket.UserId != userId)
                    return Forbid();

                ticketDto = ToDto(ticket);

                _cache.Set(cacheKey, ticketDto, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
                });
            }

            return Ok(ticketDto);
        }

        // ---- DELETE /api/tickets/{id} ----
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                userId = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
                if (string.IsNullOrEmpty(userId))
                    return BadRequest(new { message = "No users found" });
            }

            var ticket = await _context.Tickets
                .Include(t => t.Trip)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (ticket is null)
                return NotFound(new { message = "Ticket not found" });

            if (ticket.UserId != userId)
                return Forbid();

            if (ticket.Trip.DepartureTime <= DateTime.Now)
                return BadRequest(new { message = "Cannot cancel after departure time" });

            _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();

            // Cache temizle
            _cache.Remove($"tickets_{userId}");
            _cache.Remove($"ticket_{id}_{userId}");

            return Ok(new { message = "Ticket cancelled", ticketId = id });
        }
    }
}
