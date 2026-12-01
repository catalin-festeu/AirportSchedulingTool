using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure
{
    public class AirportDbContext(DbContextOptions<AirportDbContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AirportDbContext).Assembly);
        }
    }
}
