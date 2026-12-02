using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    public class AirlineRepository(AirportDbContext dbContext) : IAirlineRepository
    {
        public async Task AddAsync(Airline airline, CancellationToken cancellationToken)
        {
            await dbContext.Airlines.AddAsync(airline, cancellationToken);
        }

        public async Task<Airline?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await dbContext.Airlines.AsNoTracking().FirstOrDefaultAsync(airline => airline.Id == id, cancellationToken);
        }

        public async Task<List<Airline>> ListAsync(CancellationToken cancellationToken)
        {
            return await dbContext.Airlines
                .AsNoTracking()
                .OrderBy(airline => airline.Name)
                .ThenBy(airline => airline.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
