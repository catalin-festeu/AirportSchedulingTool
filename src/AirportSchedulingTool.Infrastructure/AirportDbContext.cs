using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure
{
    public class AirportDbContext(DbContextOptions<AirportDbContext> options) : DbContext(options)
    {
        public DbSet<Airline> Airlines { get; set; }
        public DbSet<Aircraft> Aircraft { get; set; }
        public DbSet<Flight> Flights { get; set; }
        public DbSet<FlightSchedule> FlightSchedules { get; set; }
        public DbSet<Booking> Bookings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AirportDbContext).Assembly);
        }
    }
}
