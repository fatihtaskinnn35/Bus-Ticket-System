using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using WebApplication4.Data;
using WebApplication4.Models;
using WebApplication4.Models.Dto;

namespace WebApplication4.Controllers.Api
{
    [ApiController]
    [Route("api/trips")]
    public class TripsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IDistributedCache _cache;

        public TripsApiController(ApplicationDbContext context, IDistributedCache cache)
        {
            _context = context;
            _cache = cache;
        }

        // ===================== GET ALL =====================
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAllTrips()
        {
            const string cacheKey = "all_trips";
            var cachedData = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrEmpty(cachedData))
            {
                var tripsFromCache = JsonSerializer.Deserialize<List<object>>(cachedData);
                return Ok(tripsFromCache);
            }

            var trips = await _context.Trips
                .AsNoTracking()
                .Select(t => new
                {
                    t.Id,
                    t.TripNo,
                    t.DepartureTime,
                    t.ArrivalTime,
                    t.Price,
                    t.OriginId,
                    t.DestinationId
                })
                .Cast<object>()
                .ToListAsync();

            var options = new DistributedCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(5));

            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(trips), options);

            return Ok(trips);
        }

        // ===================== GET BY ID =====================
        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetTrip(int id)
        {
            string cacheKey = $"trip_{id}";
            var cachedData = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrEmpty(cachedData))
            {
                var tripFromCache = JsonSerializer.Deserialize<object>(cachedData);
                return Ok(tripFromCache);
            }

            var trip = await _context.Trips
                .Where(t => t.Id == id)
                .Select(t => new
                {
                    t.Id,
                    t.TripNo,
                    t.DepartureTime,
                    t.ArrivalTime,
                    t.Price,
                    t.OriginId,
                    t.DestinationId
                })
                .FirstOrDefaultAsync();

            if (trip == null)
                return NotFound(new { message = "Trip not found" });

            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(trip),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                });

            return Ok(trip);
        }

        // ===================== SEARCH =====================
        [AllowAnonymous]
        [HttpGet("search")]
        public async Task<IActionResult> Search(
            [FromQuery] int? originId,
            [FromQuery] int? destinationId,
            [FromQuery] DateTime? date,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sort = "departure",
            [FromQuery] string? dir = "asc")
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0 || pageSize > 100) pageSize = 10;

            string cacheKey = $"search_{originId}_{destinationId}_{date?.ToString("yyyyMMdd")}_{page}_{pageSize}_{sort}_{dir}";
            var cachedData = await _cache.GetStringAsync(cacheKey);

            if (!string.IsNullOrEmpty(cachedData))
            {
                var resultFromCache = JsonSerializer.Deserialize<object>(cachedData);
                return Ok(resultFromCache);
            }

            var q = _context.Trips.AsQueryable();

            if (originId.HasValue) q = q.Where(t => t.OriginId == originId.Value);
            if (destinationId.HasValue) q = q.Where(t => t.DestinationId == destinationId.Value);
            if (date.HasValue)
            {
                var day = date.Value.Date;
                q = q.Where(t => t.DepartureTime.Date == day);
            }

            bool asc = string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase);
            q = (sort ?? "").ToLower() switch
            {
                "price" => asc ? q.OrderBy(t => t.Price) : q.OrderByDescending(t => t.Price),
                "arrival" => asc ? q.OrderBy(t => t.ArrivalTime) : q.OrderByDescending(t => t.ArrivalTime),
                _ => asc ? q.OrderBy(t => t.DepartureTime) : q.OrderByDescending(t => t.DepartureTime),
            };

            var total = await q.CountAsync();
            var items = await q
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new
                {
                    t.Id,
                    t.TripNo,
                    t.DepartureTime,
                    t.ArrivalTime,
                    t.Price,
                    Origin = t.OriginId,
                    Destination = t.DestinationId
                })
                .ToListAsync();

            var result = new { page, pageSize, total, items };

            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(result),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
                });

            return Ok(result);
        }

        // ===================== CREATE =====================
        [Authorize(AuthenticationSchemes = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)]
        [HttpPost]
        public async Task<IActionResult> CreateTrip([FromBody] TripDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (dto.DepartureTime >= dto.ArrivalTime)
                return BadRequest(new { message = "Arrival time must be after departure time" });

            var trip = new Trip
            {
                TripNo = dto.TripNo,
                DepartureTime = dto.DepartureTime,
                ArrivalTime = dto.ArrivalTime,
                Price = dto.Price,
                OriginId = dto.OriginId,
                DestinationId = dto.DestinationId
            };

            _context.Trips.Add(trip);
            await _context.SaveChangesAsync();

            // Cache’i temizle
            await _cache.RemoveAsync("all_trips");

            return Ok(trip);
        }
    }
}
