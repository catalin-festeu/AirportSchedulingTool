using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    public class BookingRepository(AirportDbContext dbContext) : IBookingRepository
    {
        public async Task<Booking?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await dbContext.Bookings.AsNoTracking()
                .FirstOrDefaultAsync(booking => booking.Id == id, cancellationToken);
        }

        public async Task<Booking?> GetByConfirmationCodeAsync(
            string confirmationCode, CancellationToken cancellationToken)
        {
            return await dbContext.Bookings.AsNoTracking()
                .FirstOrDefaultAsync(booking => booking.ConfirmationCode == confirmationCode, cancellationToken);
        }

        public async Task AddAsync(
            Booking booking, CancellationToken cancellationToken)
        {
            await dbContext.Bookings.AddAsync(booking, cancellationToken);
        }
    }
}
