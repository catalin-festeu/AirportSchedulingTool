using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Abstractions
{
    public interface IBookingRepository
    {
        Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

        Task<Booking?> GetByConfirmationCodeAsync(string confirmationCode, CancellationToken cancellationToken);

        Task AddAsync(Booking booking, CancellationToken cancellationToken);
    }
}
