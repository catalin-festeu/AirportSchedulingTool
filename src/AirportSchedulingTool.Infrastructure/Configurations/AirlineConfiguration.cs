using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportSchedulingTool.Infrastructure.Configurations
{
    public class AirlineConfiguration : IEntityTypeConfiguration<Airline>
    {
        public void Configure(EntityTypeBuilder<Airline> builder)
        {
            builder.HasKey(airline => airline.Id);

            builder.Property(airline => airline.Code)
                .HasConversion(code => code.Value, value => ReadCode(value))
                .HasMaxLength(2)
                .IsRequired();

            builder.HasIndex(airline => airline.Code).IsUnique();

            builder.Property(airline => airline.Name).IsRequired();
        }

        private static IataAirlineCode ReadCode(string value)
        {
            if (IataAirlineCode.TryCreate(value, out var code))
            {
                return code;
            }

            throw new InvalidOperationException("The stored airline code is invalid.");
        }
    }
}
