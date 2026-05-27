using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace WebApplication4.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IConfiguration _config;

        public DashboardController(IConfiguration config)
        {
            _config = config;
        }

        public IActionResult Index()
        {
            var loginStats = new List<LoginStats>();
            var userStats = new List<UserStats>();

            using (var conn = new SqlConnection(_config.GetConnectionString("DefaultConnection")))
            {
                conn.Open();

                // --- Günlük Login / Logout ---
                var cmd1 = new SqlCommand(@"
                    SELECT 
                        CAST([LogDate] AS DATE) AS LogDay,
                        SUM(CASE WHEN [Message] LIKE N'✅ Kullanıcı giriş%' THEN 1 ELSE 0 END) AS LoginCount,
                        SUM(CASE WHEN [Message] LIKE N'👋 Kullanıcı çıkış%' THEN 1 ELSE 0 END) AS LogoutCount
                    FROM [Logs]
                    WHERE [LogDate] >= DATEADD(DAY, -7, GETDATE())
                    GROUP BY CAST([LogDate] AS DATE)
                    ORDER BY LogDay ASC;", conn);

                using (var reader = cmd1.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        loginStats.Add(new LoginStats
                        {
                            Day = Convert.ToDateTime(reader["LogDay"]).ToString("yyyy-MM-dd"),
                            Logins = Convert.ToInt32(reader["LoginCount"]),
                            Logouts = Convert.ToInt32(reader["LogoutCount"])
                        });
                    }
                }

                // --- Kullanıcı Bazlı Login / Logout ---
                var cmd2 = new SqlCommand(@"
                    SELECT 
                        SUBSTRING([Message], CHARINDEX('Email=', [Message]) + 6, 
                                  CHARINDEX(',', [Message] + ',') - CHARINDEX('Email=', [Message]) - 6) AS UserEmail,
                        MAX(CASE WHEN [Message] LIKE N'✅ Kullanıcı giriş%' THEN [LogDate] END) AS [LastLogin],
                        MAX(CASE WHEN [Message] LIKE N'👋 Kullanıcı çıkış%' THEN [LogDate] END) AS [LastLogout],
                        SUM(CASE WHEN [Message] LIKE N'✅ Kullanıcı giriş%' THEN 1 ELSE 0 END) AS TotalLogins,
                        SUM(CASE WHEN [Message] LIKE N'👋 Kullanıcı çıkış%' THEN 1 ELSE 0 END) AS TotalLogouts
                    FROM [Logs]
                    WHERE ([Message] LIKE N'✅ Kullanıcı giriş%' 
                        OR [Message] LIKE N'👋 Kullanıcı çıkış%')
                      AND [LogDate] >= DATEADD(DAY, -7, GETDATE())
                    GROUP BY SUBSTRING([Message], CHARINDEX('Email=', [Message]) + 6, 
                                       CHARINDEX(',', [Message] + ',') - CHARINDEX('Email=', [Message]) - 6)
                    ORDER BY TotalLogins DESC;", conn);

                using (var reader = cmd2.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        userStats.Add(new UserStats
                        {
                            UserEmail = reader["UserEmail"].ToString(),
                            TotalLogins = Convert.ToInt32(reader["TotalLogins"]),
                            TotalLogouts = Convert.ToInt32(reader["TotalLogouts"]),
                            LastLogin = reader["LastLogin"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["LastLogin"]),
                            LastLogout = reader["LastLogout"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(reader["LastLogout"])
                        });
                    }
                }
            }

            // 👇 ViewModel
            var vm = new DashboardViewModel
            {
                LoginStats = loginStats,
                UserStats = userStats
            };

            return View(vm);
        }
    }

    // Günlük login/logout istatistiği
    public class LoginStats
    {
        public string Day { get; set; }
        public int Logins { get; set; }
        public int Logouts { get; set; }
    }

    // Kullanıcı bazlı istatistik
    public class UserStats
    {
        public string UserEmail { get; set; }
        public int TotalLogins { get; set; }
        public int TotalLogouts { get; set; }
        public DateTime LastLogin { get; set; }
        public DateTime LastLogout { get; set; } // artık SQL’den geliyor
    }

    // Dashboard sayfasının ViewModel'i
    public class DashboardViewModel
    {
        public List<LoginStats> LoginStats { get; set; }
        public List<UserStats> UserStats { get; set; }
    }
}
