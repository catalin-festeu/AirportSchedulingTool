using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Application.Services;
using AirportSchedulingTool.Application.Validators;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Moq;

namespace AirportSchedulingTool.UnitTests.Application.UnitTests
{
    public class BookingServiceTests
    {
        private readonly Mock<IScheduleRepository> _schedules;
        private readonly Mock<IBookingRepository> _bookings;
        private readonly Mock<IUnitOfWork> _unitOfWork;
        private readonly Mock<TimeProvider> _clock;
        private readonly BookingService _service;

        public BookingServiceTests()
        {
            _schedules = new Mock<IScheduleRepository>();
            _bookings = new Mock<IBookingRepository>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _clock = new Mock<TimeProvider>();
            _service = new BookingService(_schedules.Object, _bookings.Object, _unitOfWork.Object,
                new CreateBookingCommandValidator(), _clock.Object, Mock.Of<ILogger<BookingService>>());
        }

        [Theory]
        [InlineData(true, 1, nameof(CreateBookingCommand.ScheduleId))]
        [InlineData(false, 0, nameof(CreateBookingCommand.Quantity))]
        [InlineData(false, -1, nameof(CreateBookingCommand.Quantity))]
        public async Task CreateAsync_InvalidCommand_ThrowsFieldValidationBeforeLoading(
            bool emptyScheduleId, int quantity, string propertyName)
        {
            // Arrange
            var command = new CreateBookingCommand(emptyScheduleId ? Guid.Empty : Guid.NewGuid(), quantity);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => _service.CreateAsync(command, CancellationToken.None));

            // Assert
            var error = Assert.Single(exception.Errors);
            Assert.Equal(propertyName, error.PropertyName);
            _schedules.Verify(repo => repo.GetTrackedByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            VerifyNoWrite();
        }

        [Fact]
        public async Task CreateAsync_MissingSchedule_ReturnsNotFound()
        {
            // Arrange
            var command = new CreateBookingCommand(Guid.NewGuid(), 1);
            _schedules.Setup(repo => repo.GetTrackedByIdAsync(command.ScheduleId, CancellationToken.None))
                .ReturnsAsync((FlightSchedule?)null);

            // Act
            var result = await _service.CreateAsync(command, CancellationToken.None);

            // Assert
            Assert.Equal(ScheduleErrors.NotFound, result.Error);
            VerifyNoWrite();
        }

        [Theory]
        [InlineData(true, 1)]
        [InlineData(false, 0)]
        [InlineData(false, -1)]
        public async Task CreateAsync_CanceledOrDepartedSchedule_ReturnsUnavailable(bool canceled, int minutesUntilDeparture)
        {
            // Arrange
            var now = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = CreateSchedule(now.AddMinutes(minutesUntilDeparture), 1);
            if (canceled)
            {
                schedule.Cancel();
            }

            var command = new CreateBookingCommand(schedule.Id, 1);
            _clock.Setup(clock => clock.GetUtcNow()).Returns(now);
            _schedules.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, CancellationToken.None)).ReturnsAsync(schedule);

            // Act
            var result = await _service.CreateAsync(command, CancellationToken.None);

            // Assert
            Assert.Equal(BookingErrors.ScheduleUnavailable, result.Error);
            Assert.Equal(1, schedule.RemainingSeats);
            VerifyNoWrite();
        }

        [Fact]
        public async Task CreateAsync_QuantityExceedsCapacity_ReturnsInsufficientSeats()
        {
            // Arrange
            var now = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = CreateSchedule(now.AddHours(1), 1);
            var command = new CreateBookingCommand(schedule.Id, 2);
            _clock.Setup(clock => clock.GetUtcNow()).Returns(now);
            _schedules.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, CancellationToken.None)).ReturnsAsync(schedule);

            // Act
            var result = await _service.CreateAsync(command, CancellationToken.None);

            // Assert
            Assert.Equal(BookingErrors.InsufficientSeats, result.Error);
            Assert.Equal(1, schedule.RemainingSeats);
            VerifyNoWrite();
        }

        [Fact]
        public async Task CreateAsync_QuantityMatchesCapacity_SavesBookingWithHexCodeAndReservesAllSeats()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var now = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = CreateSchedule(now.AddHours(1), 2);
            var command = new CreateBookingCommand(schedule.Id, 2);
            _clock.Setup(clock => clock.GetUtcNow()).Returns(now);
            _schedules.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, cancellation.Token)).ReturnsAsync(schedule);
            _bookings.Setup(repo => repo.AddAsync(It.IsAny<Booking>(), cancellation.Token)).Returns(Task.CompletedTask);
            _unitOfWork.Setup(work => work.SaveChangesAsync(cancellation.Token)).Returns(Task.CompletedTask);

            // Act
            var result = await _service.CreateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            var response = result.Value;
            Assert.Equal(schedule.Id, response.ScheduleId);
            Assert.Equal(2, response.Quantity);
            Assert.Matches("^[0-9A-F]{12}$", response.ConfirmationCode);
            Assert.Equal(0, schedule.RemainingSeats);
            _bookings.Verify(repo => repo.AddAsync(It.Is<Booking>(booking =>
                booking.Id == response.Id && booking.FlightScheduleId == response.ScheduleId
                && booking.Quantity == response.Quantity && booking.ConfirmationCode == response.ConfirmationCode),
                cancellation.Token), Times.Once);
            _unitOfWork.Verify(work => work.SaveChangesAsync(cancellation.Token), Times.Once);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CreateAsync_ExpectedSaveFailure_ReturnsConflictWithoutRetry(bool duplicateCode)
        {
            // Arrange
            var now = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = CreateSchedule(now.AddHours(1), 1);
            var cause = new InvalidOperationException();
            Exception exception = duplicateCode
                ? new DuplicateBookingConfirmationCodeException(cause)
                : new ScheduleConcurrencyException(cause);
            _clock.Setup(clock => clock.GetUtcNow()).Returns(now);
            _schedules.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, CancellationToken.None)).ReturnsAsync(schedule);
            _bookings.Setup(repo => repo.AddAsync(It.IsAny<Booking>(), CancellationToken.None)).Returns(Task.CompletedTask);
            _unitOfWork.Setup(work => work.SaveChangesAsync(CancellationToken.None)).ThrowsAsync(exception);

            // Act
            var result = await _service.CreateAsync(new CreateBookingCommand(schedule.Id, 1), CancellationToken.None);

            // Assert
            Assert.Equal(duplicateCode ? BookingErrors.ConfirmationCodeConflict : ScheduleErrors.ConcurrentModification, result.Error);
            _unitOfWork.Verify(work => work.SaveChangesAsync(CancellationToken.None), Times.Once);
        }

        [Fact]
        public async Task GetByConfirmationCodeAsync_ExistingCode_ReturnsBooking()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var booking = new Booking(Guid.NewGuid(), 2, "A1B2C3D4E5F6");
            _bookings.Setup(repo => repo.GetByConfirmationCodeAsync(booking.ConfirmationCode, cancellation.Token))
                .ReturnsAsync(booking);

            // Act
            var result = await _service.GetByConfirmationCodeAsync(booking.ConfirmationCode, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(booking.Id, result.Value.Id);
            Assert.Equal(booking.FlightScheduleId, result.Value.ScheduleId);
            Assert.Equal(booking.Quantity, result.Value.Quantity);
            Assert.Equal(booking.ConfirmationCode, result.Value.ConfirmationCode);
            VerifyNoWrite();
        }

        [Fact]
        public async Task GetByConfirmationCodeAsync_UnknownCode_ReturnsNotFound()
        {
            // Arrange
            const string confirmationCode = "000000000000";
            var token = CancellationToken.None;
            _bookings.Setup(repo => repo.GetByConfirmationCodeAsync(confirmationCode, token))
                .ReturnsAsync((Booking?)null);

            // Act
            var result = await _service.GetByConfirmationCodeAsync(confirmationCode, token);

            // Assert
            Assert.Equal(BookingErrors.NotFound, result.Error);
            VerifyNoWrite();
        }

        private void VerifyNoWrite()
        {
            _bookings.Verify(repo => repo.AddAsync(It.IsAny<Booking>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        private static FlightSchedule CreateSchedule(DateTimeOffset departure, int capacity)
        {
            Assert.True(IataAircraftCode.TryCreate("738", out var aircraftCode));
            Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));
            var aircraft = new Aircraft("Boeing 737-800", aircraftCode, Guid.NewGuid(), tailNumber, capacity);
            return new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(2));
        }
    }
}
