using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportSchedulingTool.Infrastructure.Configurations
{
    public class BookingConfiguration : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.HasKey(booking => booking.Id);

            builder.Property(booking => booking.BookingStatus)
                   .HasConversion<string>();

            builder.Property(booking => booking.ConfirmationCode).IsRequired();
            builder.HasIndex(booking => booking.ConfirmationCode).IsUnique();

            builder.HasOne<FlightSchedule>()
                .WithMany()
                .HasForeignKey(booking => booking.FlightScheduleId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
