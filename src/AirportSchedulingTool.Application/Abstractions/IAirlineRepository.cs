using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IAirlineRepository
    {
        void Add(Airline airline);
        Task<Airline?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
        Task<List<Airline>> ListAsync(CancellationToken cancellationToken);
    }
}
