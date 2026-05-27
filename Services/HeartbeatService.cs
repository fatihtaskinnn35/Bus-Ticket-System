using Microsoft.Extensions.Logging;

namespace WebApplication4.Services
{
    public class HeartbeatService
    {
        private readonly ILogger<HeartbeatService> _logger;

        public HeartbeatService(ILogger<HeartbeatService> logger)
        {
            _logger = logger;
        }

        public void WriteHeartbeat()
        {
            _logger.LogInformation("💓 Heartbeat: Sistem ayakta {time}", DateTime.Now);
        }
    }
}
