using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IScheduleRepository
    {
        Task AddAsync(FlightSchedule schedule, CancellationToken cancellationToken);

        void Remove(FlightSchedule schedule);

        Task<FlightSchedule?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);

        Task<ScheduleDetailRow?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        Task<bool> HasAircraftConflictAsync(
            Guid aircraftId,
            DateTimeOffset departure,
            DateTimeOffset arrival,
            Guid? excludedScheduleId,
            CancellationToken cancellationToken);

        Task<List<ScheduleSearchRow>> SearchAsync(
            IataAirportCode origin,
            IataAirportCode destination,
            DateOnly departureDate,
            int offset,
            int pageSize,
            CancellationToken cancellationToken);
    }
}
