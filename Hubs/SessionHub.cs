using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace WebApplication4.Hubs
{
    public class SessionHub : Hub
    {
        // Tüm clientlere veya belirli userId'ye session expired mesajı atabilirsin
        public async Task ForceLogout(string userId)
        {
            await Clients.User(userId).SendAsync("SessionExpired");
        }
    }
}
