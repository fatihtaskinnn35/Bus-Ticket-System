using Microsoft.AspNetCore.SignalR;
using WebApplication4.Hubs;

namespace WebApplication4.Logging
{
    public class SignalRLogger
    {
        private readonly IHubContext<LoggingHub> _hubContext;

        public SignalRLogger(IHubContext<LoggingHub> hubContext)
        {
            _hubContext = hubContext;
        }

        /// <summary>
        /// SignalR üzerinden log gönderir.
        /// </summary>
        /// <param name="userId">Kullanıcı kimliği veya adı</param>
        /// <param name="action">Yapılan işlem</param>
        /// <param name="level">Log seviyesi: Info, Warning, Error</param>
        public void SendLog(string userId, string action, string level = "Info")
        {
            var time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            _hubContext.Clients.All.SendAsync("ReceiveLog", userId, action, time, level);
        }
    }
}
