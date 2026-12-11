using BusStationWPF.Models;
using Microsoft.EntityFrameworkCore;

namespace BusStationWPF.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Trip> Trips { get; set; }
        public DbSet<Route> Routes { get; set; }
        public DbSet<Bus> Buses { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Passenger> Passengers { get; set; }
        public DbSet<Driver> Drivers { get; set; } 

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            string connectionString = "Host=localhost;Port=5433;Database=buses2;Username=postgres;Password=Andr1234;";
            optionsBuilder.UseNpgsql(connectionString);
        }
    }
}