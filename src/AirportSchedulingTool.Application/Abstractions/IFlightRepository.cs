using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IFlightRepository
    {
        Task AddAsync(Flight flight, CancellationToken cancellationToken);
        Task<Flight?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    }
}
