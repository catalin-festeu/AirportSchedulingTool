using System.Security.Cryptography;
using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Common.Results;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace AirportSchedulingTool.Application.Services
{
    public class BookingService(
        IScheduleRepository scheduleRepository,
        IBookingRepository bookingRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateBookingCommand> validator,
        TimeProvider timeProvider,
        ILogger<BookingService> logger)
    {
        public async Task<Result<BookingResponse>> CreateAsync(
            CreateBookingCommand command, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(command, cancellationToken);

            var schedule = await scheduleRepository.GetTrackedByIdAsync(command.ScheduleId, cancellationToken);
            if (schedule is null)
            {
                return Result<BookingResponse>.Failure(ScheduleErrors.NotFound);
            }

            var now = timeProvider.GetUtcNow();
            if (schedule.ScheduleStatus == ScheduleStatus.Canceled || schedule.DepartureUtc <= now)
            {
                return Result<BookingResponse>.Failure(BookingErrors.ScheduleUnavailable);
            }

            if (!schedule.CanReserveSeats(command.Quantity))
            {
                return Result<BookingResponse>.Failure(BookingErrors.InsufficientSeats);
            }

            var confirmationCode = Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
            var booking = new Booking(schedule.Id, command.Quantity, confirmationCode);
            
            schedule.ReserveSeats(command.Quantity);
            await bookingRepository.AddAsync(booking, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ScheduleConcurrencyException)
            {
                return Result<BookingResponse>.Failure(ScheduleErrors.ConcurrentModification);
            }
            catch (DuplicateBookingConfirmationCodeException)
            {
                return Result<BookingResponse>.Failure(BookingErrors.ConfirmationCodeConflict);
            }

            logger.LogInformation("Created booking {BookingId} for schedule {ScheduleId} with {SeatQuantity} seats",
                booking.Id, schedule.Id, booking.Quantity);

            return Result<BookingResponse>.Success(ToResponse(booking));
        }

        public async Task<Result<BookingResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var booking = await bookingRepository.GetByIdAsync(id, cancellationToken);
            return booking is null
                ? Result<BookingResponse>.Failure(BookingErrors.NotFound)
                : Result<BookingResponse>.Success(ToResponse(booking));
        }

        public async Task<Result<BookingResponse>> GetByConfirmationCodeAsync(
            string confirmationCode, CancellationToken cancellationToken)
        {
            var booking = await bookingRepository.GetByConfirmationCodeAsync(confirmationCode, cancellationToken);
            return booking is null
                ? Result<BookingResponse>.Failure(BookingErrors.NotFound)
                : Result<BookingResponse>.Success(ToResponse(booking));
        }

        private static BookingResponse ToResponse(Booking booking)
        {
            return new BookingResponse(booking.Id, booking.FlightScheduleId, booking.Quantity, booking.ConfirmationCode);
        }
    }
}
