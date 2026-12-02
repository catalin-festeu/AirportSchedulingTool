using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    public class AircraftRepository(AirportDbContext dbContext) : IAircraftRepository
    {
        public async Task AddAsync(Aircraft aircraft, CancellationToken cancellationToken)
        {
            await dbContext.Aircraft.AddAsync(aircraft, cancellationToken);
        }

        public async Task<Aircraft?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await dbContext.Aircraft.AsNoTracking().FirstOrDefaultAsync(aircraft => aircraft.Id == id, cancellationToken);
        }

        public async Task<List<AircraftListRow>> ListAsync(
            int? minimumSeatCapacity, CancellationToken cancellationToken)
        {
            var aircraft = dbContext.Aircraft.AsNoTracking();
            if (minimumSeatCapacity is int minimum)
            {
                aircraft = aircraft.Where(item => item.SeatCapacity >= minimum);
            }

            var query = from item in aircraft
                        join airline in dbContext.Airlines.AsNoTracking() on item.AirlineCodeId equals airline.Id
                        orderby item.Model, item.Id
                        select new AircraftListRow(item, airline);

            return await query.ToListAsync(cancellationToken);
        }
    }
}
