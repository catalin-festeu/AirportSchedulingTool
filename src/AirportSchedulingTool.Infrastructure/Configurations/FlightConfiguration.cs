using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportSchedulingTool.Infrastructure.Configurations
{
    public class FlightConfiguration : IEntityTypeConfiguration<Flight>
    {
        public void Configure(EntityTypeBuilder<Flight> builder)
        {
            builder.HasKey(flight => flight.Id);

            builder.Property(flight => flight.FlightNumber)
                .HasConversion(number => number.Value, value => ReadFlightNumber(value))
                .HasMaxLength(5)
                .IsRequired();

            builder.Property(flight => flight.OriginAirportCode)
                .HasConversion(code => code.Value, value => ReadAirportCode(value))
                .HasMaxLength(3)
                .IsRequired();

            builder.Property(flight => flight.DestinationAirportCode)
                .HasConversion(code => code.Value, value => ReadAirportCode(value))
                .HasMaxLength(3)
                .IsRequired();

            builder.HasIndex(flight => new { flight.OriginAirportCode, flight.DestinationAirportCode });

            builder.HasOne<Airline>()
                .WithMany()
                .HasForeignKey(flight => flight.AirlineId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private static FlightNumber ReadFlightNumber(string value)
        {
            if (value.Length == 5 &&
                IataAirlineCode.TryCreate(value[..2], out var airlineCode) &&
                FlightNumber.TryCreate(airlineCode, value[2..], out var number))
            {
                return number;
            }

            throw new InvalidOperationException("The stored flight number is invalid.");
        }

        private static IataAirportCode ReadAirportCode(string value)
        {
            if (IataAirportCode.TryCreate(value, out var code))
            {
                return code;
            }

            throw new InvalidOperationException("The stored airport code is invalid.");
        }
    }
}
