using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApplication4.Models;

namespace WebApplication4.Data
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Terminal> Terminals { get; set; } = default!;
        public DbSet<Trip> Trips { get; set; } = default!;
        public DbSet<UserTrip> UserTrips { get; set; } = default!;
        public DbSet<Ticket> Tickets { get; set; } = default!;
        public DbSet<Seat> Seats { get; set; } = default!;
       
        public DbSet<AppLog> AppLogs { get; set; }



        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Trip - Terminal ilişkileri
            builder.Entity<Trip>()
                .HasOne(t => t.DepartureTerminal)
                .WithMany()
                .HasForeignKey(t => t.DepartureTerminalId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Trip>()
                .HasOne(t => t.ArrivalTerminal)
                .WithMany()
                .HasForeignKey(t => t.ArrivalTerminalId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Trip>()
                .HasOne(t => t.Origin)
                .WithMany()
                .HasForeignKey(t => t.OriginId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Trip>()
                .HasOne(t => t.Destination)
                .WithMany()
                .HasForeignKey(t => t.DestinationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Index performans için
            builder.Entity<Trip>()
                .HasIndex(t => new { t.OriginId, t.DestinationId, t.Departure });

            // Ticket için koltuk unique constraint
            builder.Entity<Ticket>()
                .HasIndex(t => new { t.TripId, t.SeatId })
                .IsUnique()
                .HasFilter("[SeatId] IS NOT NULL");

            // Seat - Trip ilişkisi
            builder.Entity<Seat>()
                .HasOne(s => s.Trip)
                .WithMany(t => t.Seats)
                .HasForeignKey(s => s.TripId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
