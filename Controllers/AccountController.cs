// Controllers/AccountController.cs

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using WebApplication4.Models;
using WebApplication4.Models.Account;
using WebApplication4.Logging;   // 👈 SignalRLogger
using WebApplication4.Data;      // 👈 AppLog
using WebApplication4.Hubs;      // 👈 SessionHub için

namespace WebApplication4.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<AccountController> _logger;
        private readonly ILogger _eventLogger;
        private readonly ApplicationDbContext _context;
        private readonly SignalRLogger _signalRLogger;
        private readonly IHubContext<SessionHub> _hubContext; // 👈 SessionHub

        public AccountController(
            SignInManager<IdentityUser> signInManager,
            UserManager<IdentityUser> userManager,
            ILogger<AccountController> logger,
            ILoggerFactory loggerFactory,
            ApplicationDbContext context,
            SignalRLogger signalRLogger,
            IHubContext<SessionHub> hubContext)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
            _eventLogger = loggerFactory.CreateLogger("EventLogger");
            _context = context;
            _signalRLogger = signalRLogger;
            _hubContext = hubContext;
        }

        // ========================= LOGIN =========================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email)
                    ?? await _userManager.FindByNameAsync(model.Email);

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            if (user == null)
            {
                _logger.LogWarning("❌ Giriş denemesi başarısız. Email={Email}, IP={IP}", model.Email, ip);
                _signalRLogger.SendLog(model.Email, "Geçersiz kullanıcı ile giriş denemesi", "Warning");

                ModelState.AddModelError(string.Empty, "Geçersiz giriş bilgisi.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                // ✅ Tek oturum için SecurityStamp yenile
                await _userManager.UpdateSecurityStampAsync(user);

                // 🔥 Yeni login olunca mevcut session’ları iptal et
                await _signInManager.SignInAsync(user, isPersistent: model.RememberMe);

                // 👇 SignalR Hub üzerinden “SessionExpired” gönder
                await _hubContext.Clients.User(user.Id).SendAsync("SessionExpired");

                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    _eventLogger.LogInformation("👑 Admin giriş yaptı: Email={Email}, UserId={UserId}, IP={IP}",
                        user.Email, user.Id, ip);

                    var log = new AppLog { UserId = user.Id, Action = "👑 Admin giriş yaptı", TimeStamp = DateTime.Now };
                    _context.AppLogs.Add(log);
                    await _context.SaveChangesAsync();

                    _signalRLogger.SendLog(user.Id, "👑 Admin giriş yaptı", "Info");

                    return RedirectToAction("Index", "Admin"); // 👑 Admin paneline
                }
                else
                {
                    _eventLogger.LogInformation("✅ Kullanıcı giriş yaptı: Email={Email}, UserId={UserId}, IP={IP}",
                        user.Email, user.Id, ip);

                    var log = new AppLog { UserId = user.Id, Action = "Kullanıcı giriş yaptı", TimeStamp = DateTime.Now };
                    _context.AppLogs.Add(log);
                    await _context.SaveChangesAsync();

                    _signalRLogger.SendLog(user.Id, "Kullanıcı giriş yaptı", "Info");

                    return RedirectToAction("Index", "Trips"); // Normal kullanıcı
                }
            }

            _logger.LogWarning("⚠️ Giriş başarısız. Email={Email}, UserId={UserId}, IP={IP}",
                user.Email, user.Id, ip);

            _signalRLogger.SendLog(user.Id ?? model.Email, "Geçersiz şifre ile giriş denemesi", "Warning");

            ModelState.AddModelError(string.Empty, "Geçersiz giriş bilgisi.");
            return View(model);
        }

        // ========================= LOGOUT =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var email = User.Identity?.Name ?? "Anonim";
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            var user = await _userManager.GetUserAsync(User);

            if (user != null && await _userManager.IsInRoleAsync(user, "Admin"))
            {
                // 👑 Admin çıkışı
                await _signInManager.SignOutAsync();

                _eventLogger.LogInformation("👑 Admin çıkış yaptı: Email={Email}, IP={IP}", email, ip);

                var log = new AppLog { UserId = user.Id, Action = "👑 Admin çıkış yaptı", TimeStamp = DateTime.Now };
                _context.AppLogs.Add(log);
                await _context.SaveChangesAsync();

                _signalRLogger.SendLog(user.Id, "👑 Admin çıkış yaptı", "Info");
            }
            else
            {
                // 👤 Normal kullanıcı çıkışı
                await _signInManager.SignOutAsync();

                _eventLogger.LogInformation("👋 Kullanıcı çıkış yaptı: Email={Email}, IP={IP}", email, ip);

                var log = new AppLog { UserId = email, Action = "Kullanıcı çıkış yaptı", TimeStamp = DateTime.Now };
                _context.AppLogs.Add(log);
                await _context.SaveChangesAsync();

                _signalRLogger.SendLog(email, "Kullanıcı çıkış yaptı", "Info");
            }

            return RedirectToAction("Index", "Home");
        }

        // ========================= REGISTER =========================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl)
        {
            if (!ModelState.IsValid)
                return View("Login", new LoginViewModel { Email = model.Email });

            var user = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            if (result.Succeeded)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.GivenName, model.FirstName ?? string.Empty),
                    new Claim(ClaimTypes.Surname,   model.LastName  ?? string.Empty)
                };
                await _userManager.AddClaimsAsync(user, claims);

                await _signInManager.SignInAsync(user, isPersistent: false);

                _eventLogger.LogInformation("🎉 Yeni kullanıcı kayıt oldu: Email={Email}, UserId={UserId}, IP={IP}",
                    user.Email, user.Id, ip);

                var log = new AppLog { UserId = user.Id, Action = "Yeni kullanıcı kayıt oldu", TimeStamp = DateTime.Now };
                _context.AppLogs.Add(log);
                await _context.SaveChangesAsync();

                _signalRLogger.SendLog(user.Id, "Yeni kullanıcı kayıt oldu", "Info");

                return RedirectToAction("Index", "Trips");
            }

            foreach (var err in result.Errors)
            {
                _logger.LogWarning("⚠️ Kayıt hatası. Email={Email}, IP={IP}, Hata={Error}",
                    model.Email, ip, err.Description);

                _signalRLogger.SendLog(model.Email, $"Kayıt hatası: {err.Description}", "Warning");

                ModelState.AddModelError(string.Empty, err.Description);
            }

            return View("Login", new LoginViewModel { Email = model.Email });
        }

        // ========================= ACCESS DENIED =========================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
            _logger.LogWarning("🚫 Yetkisiz erişim denemesi! IP={IP}", ip);
            _signalRLogger.SendLog("Anonim", $"Yetkisiz erişim denemesi! IP={ip}", "Warning");

            return View();
        }
    }
}
