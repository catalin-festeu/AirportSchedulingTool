using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IScheduleRepository
    {
        Task AddAsync(FlightSchedule schedule, CancellationToken cancellationToken);

        Task<ScheduleSearchRow?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        Task<List<ScheduleSearchRow>> SearchAsync(
            IataAirportCode origin,
            IataAirportCode destination,
            DateTimeOffset fromInclusive,
            DateTimeOffset? toExclusive,
            int offset,
            int pageSize,
            CancellationToken cancellationToken);
    }
}
