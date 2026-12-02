using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    internal sealed class AircraftRepository(AirportDbContext dbContext) : IAircraftRepository
    {
        public void Add(Aircraft aircraft) => dbContext.Aircraft.Add(aircraft);

        public Task<List<(Aircraft Aircraft, Airline Airline)>> ListAsync(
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
                        select new ValueTuple<Aircraft, Airline>(item, airline);

            return query.ToListAsync(cancellationToken);
        }
    }
}
