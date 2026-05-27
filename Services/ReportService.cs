using Microsoft.EntityFrameworkCore;
using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Services
{
    public class ReportService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ReportService> _logger;

        public ReportService(ApplicationDbContext context, ILogger<ReportService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Her saat çalışacak job
        public async Task ReportCancelledTickets()
        {
            var lastHour = DateTime.Now.AddHours(-1);
            var cancelled = await _context.AppLogs
                .Where(l => l.Action.Contains("Bilet iptal edildi") && l.TimeStamp >= lastHour)
                .ToListAsync();

            if (cancelled.Any())
            {
                _logger.LogInformation("⏰ Son 1 saatte iptal edilen bilet sayısı: {Count}", cancelled.Count);

                foreach (var log in cancelled)
                {
                    _logger.LogInformation("🗑️ {UserId} kullanıcısı TicketLog: {Action} (Zaman: {Time})",
                        log.UserId, log.Action, log.TimeStamp);
                }
            }
            else
            {
                _logger.LogInformation("✅ Son 1 saatte iptal edilen bilet yok.");
            }
        }
    }
}
