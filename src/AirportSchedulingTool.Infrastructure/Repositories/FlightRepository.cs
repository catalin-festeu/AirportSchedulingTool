using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    internal sealed class FlightRepository(AirportDbContext dbContext) : IFlightRepository
    {
        public void Add(Flight flight) => dbContext.Flights.Add(flight);
    }
}
