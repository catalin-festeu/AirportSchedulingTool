using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportSchedulingTool.Infrastructure.Configurations
{
    public class FlightScheduleConfiguration : IEntityTypeConfiguration<FlightSchedule>
    {
        public void Configure(EntityTypeBuilder<FlightSchedule> builder)
        {
            builder.HasKey(schedule => schedule.Id);

            builder.Property<uint>("Version").IsRowVersion();

            builder.HasIndex(schedule => new { schedule.FlightId, schedule.DepartureUtc });

            builder.Property(schedule => schedule.ScheduleStatus)
                   .HasConversion<string>();

            builder.HasOne<Flight>()
                .WithMany()
                .HasForeignKey(schedule => schedule.FlightId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Aircraft>()
                .WithMany()
                .HasForeignKey(schedule => schedule.AircraftId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
