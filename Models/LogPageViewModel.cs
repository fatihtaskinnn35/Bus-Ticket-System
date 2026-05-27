using System.Collections.Generic;

namespace WebApplication4.Models
{
    public class LogPageViewModel
    {
        public List<AppLog> Logs { get; set; } = new List<AppLog>();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
    }
}
