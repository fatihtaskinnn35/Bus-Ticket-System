using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Data;
using WebApplication4.Models;
using WebApplication4.Logging; // 👈 SignalRLogger için eklendi

namespace WebApplication4.Controllers
{
    [Authorize(Roles = "Admin")] // 👑 sadece Admin rolü erişebilir
    public class LogsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SignalRLogger _signalRLogger;
        private const int PageSize = 10; // 👈 her sayfada 10 kayıt

        public LogsController(ApplicationDbContext context, SignalRLogger signalRLogger)
        {
            _context = context;
            _signalRLogger = signalRLogger;
        }

        // ===================== INDEX (Sayfalama) =====================
        // GET: /Logs?page=1
        public async Task<IActionResult> Index(int page = 1)
        {
            if (page < 1) page = 1;

            var totalLogs = await _context.AppLogs.CountAsync();
            var totalPages = (int)Math.Ceiling(totalLogs / (double)PageSize);

            var logs = await _context.AppLogs
                .OrderByDescending(l => l.TimeStamp)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            var vm = new LogPageViewModel
            {
                Logs = logs,
                CurrentPage = page,
                TotalPages = totalPages
            };

            return View(vm);
        }

        // ===================== TEST (Fake Log ekleme) =====================
        [HttpGet]
        public async Task<IActionResult> Test()
        {
            string userId = "Fatih";
            string action = "Postman üzerinden test log";
            var time = DateTime.Now;

            // 1) DB'ye kayıt et
            var log = new AppLog
            {
                UserId = userId,
                Action = action,
                TimeStamp = time,
                Level = "Info" // 👈 ekledik
            };

            _context.AppLogs.Add(log);
            await _context.SaveChangesAsync();

            // 2) SignalR ile canlı olarak gönder
            _signalRLogger.SendLog(userId, action, "Info");

            return Ok(new { Message = "Test log gönderildi ✅", Time = time });
        }
    }
}
