using AirportSchedulingTool.Domain.Exceptions;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Domain.Entities
{
    public class Flight
    {
        public Guid Id { get; private set; }
        public Guid AirlineId { get; private set; }
        public FlightNumber FlightNumber { get; private set; } = default!;
        public IataAirportCode OriginAirportCode { get; private set; } = default!;
        public IataAirportCode DestinationAirportCode { get; private set; } = default!;

        private Flight()
        {
        }

        public Flight(
            Guid airlineId,
            FlightNumber flightNumber,
            IataAirportCode origin,
            IataAirportCode destination)
        {
            if (airlineId == Guid.Empty)
            {
                throw new ArgumentException("Flight must belong to a valid airline");
            }
            ArgumentNullException.ThrowIfNull(flightNumber);
            ArgumentNullException.ThrowIfNull(origin);
            ArgumentNullException.ThrowIfNull(destination);

            if (origin.Value == destination.Value) 
            {
                throw new DomainException("Origin and destination airports should differ when registering a flight");
            }

            Id = Guid.CreateVersion7();
            FlightNumber = flightNumber;
            AirlineId = airlineId; 
            OriginAirportCode = origin;
            DestinationAirportCode = destination;
        }
    }
}
