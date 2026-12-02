using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportSchedulingTool.Infrastructure.Configurations
{
    public class AircraftConfiguration : IEntityTypeConfiguration<Aircraft>
    {
        public void Configure(EntityTypeBuilder<Aircraft> builder)
        {
            builder.HasKey(aircraft => aircraft.Id);

            builder.Property(aircraft => aircraft.Model).IsRequired();

            builder.Property(aircraft => aircraft.AircraftCode)
                .HasConversion(code => code.Value, value => ReadAircraftCode(value))
                .HasMaxLength(3)
                .IsRequired();

            builder.Property(aircraft => aircraft.TailNumber)
                .HasConversion(number => number.Value, value => ReadTailNumber(value))
                .IsRequired();

            builder.HasIndex(aircraft => aircraft.TailNumber).IsUnique();

            builder.HasOne<Airline>()
                .WithMany()
                .HasForeignKey(aircraft => aircraft.AirlineCodeId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private static IataAircraftCode ReadAircraftCode(string value)
        {
            if (IataAircraftCode.TryCreate(value, out var code))
            {
                return code;
            }

            throw new InvalidOperationException("The stored aircraft code is invalid.");
        }

        private static TailNumber ReadTailNumber(string value)
        {
            if (TailNumber.TryCreate(value, out var number))
            {
                return number;
            }

            throw new InvalidOperationException("The stored tail number is invalid.");
        }
    }
}
