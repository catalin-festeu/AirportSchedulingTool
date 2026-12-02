using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    public class FlightRepository(AirportDbContext dbContext) : IFlightRepository
    {
        public async Task AddAsync(Flight flight, CancellationToken cancellationToken)
        {
            await dbContext.Flights.AddAsync(flight, cancellationToken);
        }

        public async Task<Flight?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await dbContext.Flights.AsNoTracking().FirstOrDefaultAsync(flight => flight.Id == id, cancellationToken);
        }
    }
}
