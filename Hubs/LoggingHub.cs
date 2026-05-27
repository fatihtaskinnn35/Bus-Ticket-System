using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace WebApplication4.Hubs
{
    public class LoggingHub : Hub
    {
        // 📜 Log gönderme (seviye dahil)
        public async Task SendLog(string userId, string action, string time, string level = "Info")
        {
            // Tüm client'lara log yayınla
            await Clients.All.SendAsync("ReceiveLog", userId, action, time, level);
        }

        // 🪑 Koltuk güncelleme (satıldı/boşaldı)
        public async Task SeatUpdated(int tripId, int seatId, bool isBooked)
        {
            // Tüm client'lara koltuk durumu gönder
            await Clients.All.SendAsync("SeatUpdated", tripId, seatId, isBooked);
        }
    }
}
