using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using AirportSchedulingTool.Infrastructure;

namespace AirportSchedulingTool.IntegrationTests
{
    internal static class PostgreSqlTestData
    {
        public static (Flight Flight, Aircraft Aircraft) AddFlightAndAircraft(AirportDbContext db, int seatCapacity)
        {
            Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));
            Assert.True(IataAirportCode.TryCreate("OTP", out var origin));
            Assert.True(IataAirportCode.TryCreate("LHR", out var destination));
            Assert.True(FlightNumber.TryCreate(airlineCode, "021", out var flightNumber));
            Assert.True(IataAircraftCode.TryCreate("738", out var aircraftCode));
            Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));

            var airline = new Airline(airlineCode, "TAROM");
            var flight = new Flight(airline.Id, flightNumber, origin, destination);
            var aircraft = new Aircraft("Boeing 737-800", aircraftCode, airline.Id, tailNumber, seatCapacity);
            db.AddRange(airline, flight, aircraft);
            return (flight, aircraft);
        }
    }
}
