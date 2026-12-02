using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Domain.Entities
{
    public class Airline
    {
        public Guid Id { get; private set; }
        public IataAirlineCode Code { get; private set; } = default!;
        public string Name { get; private set; } = string.Empty;

        public Airline(IataAirlineCode code, string name)
        {
            ArgumentNullException.ThrowIfNull(code);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            Id = Guid.CreateVersion7();
            Name = name.Trim().ToUpperInvariant();
            Code = code;
        }
    }
}
