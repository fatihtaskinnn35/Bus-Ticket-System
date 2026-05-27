using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using WebApplication4.Data;
using WebApplication4.Models;

namespace WebApplication4.Controllers.Api
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IConfiguration _config;
        private readonly ApplicationDbContext _context;

        public AuthController(
            UserManager<IdentityUser> userManager,
            IConfiguration config,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _config = config;
            _context = context;
        }

        // ---- DTO'lar ----
        public record RegisterRequest(string Email, string Password);
        public record LoginRequest(string Email, string Password);

        // ---- POST /api/auth/register ----
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest req)
        {
            var user = new IdentityUser { UserName = req.Email, Email = req.Email };
            var result = await _userManager.CreateAsync(user, req.Password);

            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "User registered successfully ✅" });
        }

        // ---- POST /api/auth/login ----
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest req)
        {
            var user = await _userManager.FindByEmailAsync(req.Email);
            if (user == null || !(await _userManager.CheckPasswordAsync(user, req.Password)))
                return Unauthorized(new { message = "Invalid email or password" });

            // ✅ Token üret
            var token = GenerateJwtToken(user);

            // 🔑 AppLogs tablosuna kayıt ekle
            _context.AppLogs.Add(new AppLog
            {
                UserId = user.Id,
                Action = "Login",
                TimeStamp = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return Ok(new { token });
        }

        // ---- POST /api/auth/logout ----
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var userId = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (userId != null)
            {
                _context.AppLogs.Add(new AppLog
                {
                    UserId = userId,
                    Action = "Logout",
                    TimeStamp = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return Ok(new { message = "User logged out ✅" });
        }

        // ---- Token üretme helper ----
        private string GenerateJwtToken(IdentityUser user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? "")
            };

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddMinutes(Convert.ToDouble(_config["Jwt:ExpireMinutes"])),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
