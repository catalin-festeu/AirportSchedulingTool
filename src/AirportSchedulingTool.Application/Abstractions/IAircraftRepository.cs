using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IAircraftRepository
    {
        void Add(Aircraft aircraft);
        Task<List<(Aircraft Aircraft, Airline Airline)>> ListAsync(
            int? minimumSeatCapacity, CancellationToken cancellationToken);
    }
}
