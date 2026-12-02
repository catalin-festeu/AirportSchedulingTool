using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IAirlineRepository
    {
        Task AddAsync(Airline airline, CancellationToken cancellationToken);
        Task<Airline?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
        Task<List<Airline>> ListAsync(CancellationToken cancellationToken);
    }
}
