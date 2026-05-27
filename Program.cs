using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NLog;
using NLog.Web;
using WebApplication4.Data;
using WebApplication4.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Hangfire;
using Hangfire.SqlServer;
using WebApplication4.Services; // HeartbeatService buradan gelecek
using System.Threading; // ThreadPool için

var logger = LogManager.Setup()
    .LoadConfigurationFromAppSettings()
    .GetCurrentClassLogger();

try
{
    logger.Info("🚀 Uygulama başlatılıyor...");

    // -------------------- THREADPOOL --------------------
    // Başlangıçta daha fazla thread hazır olsun
    ThreadPool.SetMinThreads(200, 200);

    var builder = WebApplication.CreateBuilder(args);

    // -------------------- KESTREL LIMITS --------------------
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.Limits.MaxConcurrentConnections = 10000; // aynı anda max bağlantı
        options.Limits.MaxConcurrentUpgradedConnections = 10000;
        options.Limits.MaxRequestBodySize = 52428800; // 50 MB
        options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(2);
    });

    // -------------------- LOGGING --------------------
    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    // -------------------- DATABASE --------------------
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

    // -------------------- IDENTITY --------------------
    builder.Services
        .AddDefaultIdentity<IdentityUser>(options =>
        {
            options.Password.RequiredLength = 6;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
        })
        .AddRoles<IdentityRole>() // Roller aktif
        .AddEntityFrameworkStores<ApplicationDbContext>();

    // -------------------- SINGLE SESSION --------------------
    builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    {
        options.ValidationInterval = TimeSpan.FromSeconds(1);
    });

    // -------------------- COOKIE --------------------
    builder.Services.ConfigureApplicationCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
    });

    // -------------------- AUTH (JWT + Cookie Hibrit) --------------------
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
        options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
        };
    });

    // -------------------- MVC & RAZOR --------------------
    builder.Services.AddControllersWithViews();
    builder.Services.AddSignalR();
    builder.Services.AddRazorPages();

    // -------------------- CACHING --------------------
    // MemoryCache hâlâ kalabilir ama Redis ana cache olacak
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = builder.Configuration.GetConnectionString("RedisConnection")
                                ?? "localhost:6379"; // Redis varsayılan
        options.InstanceName = "BusOps_";
    });

    // -------------------- CUSTOM SERVICES --------------------
    builder.Services.AddScoped<WebApplication4.Logging.SignalRLogger>();
    builder.Services.AddScoped<WebApplication4.Services.ReportService>();
    builder.Services.AddScoped<QrCodeService>();
    builder.Services.AddScoped<HeartbeatService>();

    // -------------------- HANGFIRE --------------------
    builder.Services.AddHangfire(config =>
        config.SetDataCompatibilityLevel(CompatibilityLevel.Version_170)
              .UseSimpleAssemblyNameTypeSerializer()
              .UseRecommendedSerializerSettings()
              .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection"),
                  new SqlServerStorageOptions
                  {
                      CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                      SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                      QueuePollInterval = TimeSpan.Zero,
                      UseRecommendedIsolationLevel = true,
                      DisableGlobalLocks = true
                  }));
    builder.Services.AddHangfireServer();

    var app = builder.Build();

    // -------------------- PIPELINE --------------------
    if (app.Environment.IsDevelopment())
    {
        app.UseDeveloperExceptionPage();
    }
    else
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();

    app.UseRouting();

    // ✅ Authentication & Authorization
    app.UseAuthentication();
    app.UseAuthorization();

    // 👇 Hangfire Dashboard
    app.UseHangfireDashboard("/hangfire");

    app.UseEndpoints(endpoints =>
    {
        endpoints.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        // 👇 SignalR Hubs
        endpoints.MapHub<WebApplication4.Hubs.LoggingHub>("/loggingHub");
        endpoints.MapHub<WebApplication4.Hubs.SessionHub>("/sessionHub");
    });

    app.MapControllers();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Trips}/{action=Index}/{Tripid?}");

    app.MapRazorPages();

    // -------------------- TEST JOB --------------------
    BackgroundJob.Schedule(() =>
        Console.WriteLine("🔥 Hangfire test job çalıştı!"), TimeSpan.FromMinutes(1));

    // -------------------- RECURRING JOBS --------------------
    RecurringJob.AddOrUpdate<ReportService>(
        "cancelled-ticket-report",
        service => service.ReportCancelledTickets(),
        Cron.Hourly);

    RecurringJob.AddOrUpdate<HeartbeatService>(
        "heartbeat-job",
        service => service.WriteHeartbeat(),
        Cron.Minutely);

    // -------------------- SEED DEFAULT DATA --------------------
    await SeedDefaultUserAndDataAsync(app.Services);

    logger.Info("✅ Uygulama başarıyla çalışıyor!");
    await app.RunAsync();
}
catch (Exception ex)
{
    logger.Error(ex, "❌ Uygulama kritik bir hata nedeniyle durdu!");
    throw;
}
finally
{
    LogManager.Shutdown();
}

// ========================= SEED METHOD =========================
async Task SeedDefaultUserAndDataAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var seedLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        // ✅ Admin rolü yoksa ekle
        if (!await roleManager.RoleExistsAsync("Admin"))
        {
            await roleManager.CreateAsync(new IdentityRole("Admin"));
            seedLogger.LogInformation("🛠️ Admin rolü oluşturuldu.");
        }

        // ✅ Fatih kullanıcısı
        var user = await userManager.FindByNameAsync("fatih")
                   ?? await userManager.FindByEmailAsync("fatih@example.com");

        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = "fatih",
                Email = "fatih@example.com",
                EmailConfirmed = true
            };

            var created = await userManager.CreateAsync(user, "Fatih123!");
            if (created.Succeeded)
            {
                await userManager.AddClaimsAsync(user, new[]
                {
                    new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.GivenName, "Fatih"),
                    new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Surname, "Kullanıcı")
                });

                await userManager.AddToRoleAsync(user, "Admin");
                seedLogger.LogInformation("👤 Yeni Admin kullanıcı eklendi: {Email}", user.Email);
            }
        }
        else
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            await userManager.ResetPasswordAsync(user, token, "Fatih123!");

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                await userManager.UpdateAsync(user);
            }

            if (!await userManager.IsInRoleAsync(user, "Admin"))
            {
                await userManager.AddToRoleAsync(user, "Admin");
                seedLogger.LogInformation("👑 Kullanıcı Admin rolüne eklendi: {Email}", user.Email);
            }

            seedLogger.LogInformation("👤 Kullanıcı bulundu ve güncellendi: {Email}", user.Email);
        }

        // ✅ Dummy data
        WebApplication4.Data.DummyData.Seed(dbContext);
        WebApplication4.Data.DummyData.UpdateDummyData(dbContext);

        seedLogger.LogInformation("🚌 DummyData başarıyla eklendi!");
        seedLogger.LogInformation("✅ Seed işlemi tamamlandı.");
    }
    catch (Exception ex)
    {
        seedLogger.LogError(ex, "❌ Seed işlemi sırasında hata oluştu!");
    }
}
