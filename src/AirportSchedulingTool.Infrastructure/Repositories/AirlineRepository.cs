using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    public class AirlineRepository(AirportDbContext dbContext) : IAirlineRepository
    {
        public void Add(Airline airline) => dbContext.Airlines.Add(airline);

        public Task<Airline?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return dbContext.Airlines.AsNoTracking().FirstOrDefaultAsync(airline => airline.Id == id, cancellationToken);
        }

        public Task<List<Airline>> ListAsync(CancellationToken cancellationToken)
        {
            return dbContext.Airlines
                .AsNoTracking()
                .OrderBy(airline => airline.Name)
                .ThenBy(airline => airline.Id)
                .ToListAsync(cancellationToken);
        }
    }
}
