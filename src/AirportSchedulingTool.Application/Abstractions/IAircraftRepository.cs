using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IAircraftRepository
    {
        Task AddAsync(Aircraft aircraft, CancellationToken cancellationToken);
        Task<Aircraft?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
        Task<List<AircraftListRow>> ListAsync(
            int? minimumSeatCapacity, CancellationToken cancellationToken);
    }
}
