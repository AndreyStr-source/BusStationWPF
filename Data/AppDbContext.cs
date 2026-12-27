using BusStationWPF.Models;
using Microsoft.EntityFrameworkCore;

namespace BusStationWPF.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext()
        {
        }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Trip> Trips { get; set; }
        public DbSet<Route> Routes { get; set; }
        public DbSet<Bus> Buses { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Passenger> Passengers { get; set; }
        public DbSet<Driver> Drivers { get; set; }
        public DbSet<Stop> Stops { get; set; }
        public DbSet<RouteStop> RouteStops { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<Payment> Payments { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                string connectionString = "Host=localhost;Port=5433;Database=buses2;Username=postgres;Password=Andr1234;";
                optionsBuilder.UseNpgsql(connectionString);
            }
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Trip>()
                .Property(t => t.DepartureDate)
                .HasColumnType("date");

            modelBuilder.Entity<Ticket>()
                .Property(t => t.SaleDate)
                .HasColumnType("timestamp with time zone");

            modelBuilder.Entity<Ticket>()
                .Property(t => t.BookedUntil)
                .HasColumnType("timestamp with time zone");

            modelBuilder.Entity<AuditLog>()
                .Property(a => a.CreatedAt)
                .HasColumnType("timestamp with time zone");

            modelBuilder.Entity<Payment>()
                .Property(p => p.PaidAt)
                .HasColumnType("timestamp with time zone");

            base.OnModelCreating(modelBuilder);
        }
    }
}