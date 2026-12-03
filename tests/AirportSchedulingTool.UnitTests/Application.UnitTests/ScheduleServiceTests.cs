using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Application.Queries;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Application.Services;
using AirportSchedulingTool.Application.Validators;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Moq;

namespace AirportSchedulingTool.UnitTests.Application.UnitTests
{
    public class ScheduleServiceTests
    {
        private readonly Mock<IScheduleRepository> _repository;
        private readonly Mock<IFlightRepository> _flights;
        private readonly Mock<IAircraftRepository> _aircraft;
        private readonly Mock<IUnitOfWork> _unitOfWork;
        private readonly Mock<ITransactionManager> _transactionManager;
        private readonly Mock<ITransaction> _transaction;
        private readonly Mock<ILogger<ScheduleService>> _logger;
        private readonly ScheduleService _service;

        public ScheduleServiceTests()
        {
            _repository = new Mock<IScheduleRepository>();
            _flights = new Mock<IFlightRepository>();
            _aircraft = new Mock<IAircraftRepository>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _transactionManager = new Mock<ITransactionManager>();
            _transaction = new Mock<ITransaction>();
            _transactionManager.Setup(manager => manager.BeginSerializableAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(_transaction.Object);
            _logger = new Mock<ILogger<ScheduleService>>();
            _service = new ScheduleService(_repository.Object, _flights.Object, _aircraft.Object, _unitOfWork.Object,
                _transactionManager.Object,
                new CreateScheduleCommandValidator(), new UpdateScheduleCommandValidator(), new SearchSchedulesQueryValidator(), _logger.Object);
        }

        [Fact]
        public async Task CreateAsync_ValidCommand_SavesUtcTimesAndInitialSeatInventory()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var flight = CreateFlight();
            var aircraft = CreateAircraft(flight.AirlineId);
            var departure = DateTimeOffset.UtcNow.AddDays(10).ToOffset(TimeSpan.FromHours(2));

            var command = new CreateScheduleCommand(flight.Id, aircraft.Id, departure, departure.AddHours(3));

            _flights.Setup(repository => repository.GetByIdAsync(flight.Id, cancellation.Token)).ReturnsAsync(flight);
            _aircraft.Setup(repository => repository.GetByIdAsync(aircraft.Id, cancellation.Token)).ReturnsAsync(aircraft);
            _unitOfWork.Setup(work => work.SaveChangesAsync(cancellation.Token)).Returns(Task.CompletedTask);

            // Act
            var result = await _service.CreateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            var scheduleId = result.Value;

            _repository.Verify(repository => repository.AddAsync(It.Is<FlightSchedule>(schedule =>
                schedule.Id == scheduleId && schedule.FlightId == flight.Id && schedule.AircraftId == aircraft.Id
                && schedule.DepartureUtc.EqualsExact(command.Departure.ToUniversalTime())
                && schedule.ArrivalUtc.EqualsExact(command.Arrival.ToUniversalTime())
                && schedule.RemainingSeats == aircraft.SeatCapacity && schedule.TotalSeats == aircraft.SeatCapacity), cancellation.Token),
                Times.Once);
            _unitOfWork.Verify(work => work.SaveChangesAsync(cancellation.Token), Times.Once);
            _transaction.Verify(transaction => transaction.CommitAsync(cancellation.Token), Times.Once);
            _transaction.Verify(transaction => transaction.DisposeAsync(), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_SerializationFailureDuringCommit_ReturnsConflictAndDisposesTransaction()
        {
            //Arrange
            var flight = CreateFlight();
            var aircraft = CreateAircraft(flight.AirlineId);
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var command = new CreateScheduleCommand(flight.Id, aircraft.Id, departure, departure.AddHours(3));
            var token = CancellationToken.None;
            var serializationFailure = new InvalidOperationException();
            
            _flights.Setup(repo => repo.GetByIdAsync(flight.Id, token)).ReturnsAsync(flight);
            _aircraft.Setup(repo => repo.GetByIdAsync(aircraft.Id, token)).ReturnsAsync(aircraft);
            _transaction.Setup(transaction => transaction.CommitAsync(token)).ThrowsAsync(serializationFailure);
            _transactionManager.Setup(manager => manager.IsSerializationFailure(serializationFailure)).Returns(true);

            //Act
            var result = await _service.CreateAsync(command, token);

            //Assert
            Assert.Equal(ScheduleErrors.ConcurrentModification, result.Error);
            _transactionManager.Verify(manager => manager.BeginSerializableAsync(token), Times.Once);
            _transaction.Verify(transaction => transaction.DisposeAsync(), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_MissingFlight_ReturnsNotFoundWithoutSaving()
        {
            // Arrange
            var departure = DateTimeOffset.UtcNow.AddDays(10);
            var command = new CreateScheduleCommand(Guid.NewGuid(), Guid.NewGuid(), departure, departure.AddHours(1));
            _flights.Setup(repository => repository.GetByIdAsync(command.FlightId, CancellationToken.None))
                .ReturnsAsync((Flight?)null);

            // Act
            var result = await _service.CreateAsync(command, CancellationToken.None);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(FlightErrors.NotFound, result.Error);
            _repository.Verify(repository => repository.AddAsync(It.IsAny<FlightSchedule>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
            _transaction.Verify(transaction => transaction.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_MissingAircraft_ReturnsNotFoundWithoutSaving()
        {
            // Arrange
            var flight = CreateFlight();
            var departure = DateTimeOffset.UtcNow.AddDays(10);

            var command = new CreateScheduleCommand(flight.Id, Guid.NewGuid(), departure, departure.AddHours(1));

            _flights.Setup(repository => repository.GetByIdAsync(flight.Id, CancellationToken.None)).ReturnsAsync(flight);
            _aircraft.Setup(repository => repository.GetByIdAsync(command.AircraftId, CancellationToken.None))
                .ReturnsAsync((Aircraft?)null);

            // Act
            var result = await _service.CreateAsync(command, CancellationToken.None);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AircraftErrors.NotFound, result.Error);
            _repository.Verify(repository => repository.AddAsync(It.IsAny<FlightSchedule>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_ArrivalEqualsDeparture_ThrowsFieldValidationBeforeReading()
        {
            // Arrange
            var departure = DateTimeOffset.UtcNow.AddDays(10);
            var command = new CreateScheduleCommand(Guid.NewGuid(), Guid.NewGuid(), departure, departure);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(command, default));

            // Assert
            var error = Assert.Single(exception.Errors);
            Assert.Equal(nameof(CreateScheduleCommand.Arrival), error.PropertyName);
            _flights.Verify(repository => repository.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            _repository.Verify(repository => repository.AddAsync(It.IsAny<FlightSchedule>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_DepartureTomorrow_SavesSchedule()
        {
            // Arrange
            var flight = CreateFlight();
            var aircraft = CreateAircraft(flight.AirlineId);
            var departure = DateTimeOffset.UtcNow.AddDays(1);
           
            var command = new CreateScheduleCommand(flight.Id, aircraft.Id, departure, departure.AddHours(1));
           
            _flights.Setup(repository => repository.GetByIdAsync(flight.Id, CancellationToken.None)).ReturnsAsync(flight);
            _aircraft.Setup(repository => repository.GetByIdAsync(aircraft.Id, CancellationToken.None)).ReturnsAsync(aircraft);

            // Act
            var result = await _service.CreateAsync(command, CancellationToken.None);

            // Assert
            Assert.True(result.IsSuccess);
            _repository.Verify(repository => repository.AddAsync(
                It.Is<FlightSchedule>(schedule => schedule.Id == result.Value && schedule.DepartureUtc == departure),
                CancellationToken.None), Times.Once);
            _unitOfWork.Verify(work => work.SaveChangesAsync(CancellationToken.None), Times.Once);
        }

        [Fact]
        public async Task SearchAsync_DateOmitted_UsesTodaysFullUtcDay()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            _repository.Setup(repository => repository.SearchAsync(
                    It.Is<IataAirportCode>(code => code.Value == "OTP"),
                    It.Is<IataAirportCode>(code => code.Value == "LHR"),
                    It.IsAny<DateOnly>(), 0, 20, cancellation.Token))
                .ReturnsAsync([]);
            var beforeSearch = DateOnly.FromDateTime(DateTime.UtcNow);

            // Act
            var schedules = await _service.SearchAsync(new SearchSchedulesQuery(" OTP ", "LHR"), cancellation.Token);

            // Assert
            var afterSearch = DateOnly.FromDateTime(DateTime.UtcNow);
            Assert.Empty(schedules);
            _repository.Verify(repository => repository.SearchAsync(
                It.Is<IataAirportCode>(code => code.Value == "OTP"), It.Is<IataAirportCode>(code => code.Value == "LHR"),
                It.Is<DateOnly>(day => day == beforeSearch || day == afterSearch),
                0, 20, cancellation.Token), Times.Once);
        }

        [Fact]
        public async Task SearchAsync_ExplicitDate_UsesFullUtcDayAndMapsThePage()
        {
            // Arrange
            var day = new DateOnly(2027, 1, 15);
            var midnight = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
           
            Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));
            Assert.True(FlightNumber.TryCreate(airlineCode, "021", out var flightNumber));
            Assert.True(IataAirportCode.TryCreate("OTP", out var origin));
            Assert.True(IataAirportCode.TryCreate("LHR", out var destination));
         
            var row = new ScheduleSearchRow(
                Guid.NewGuid(), flightNumber, origin, destination, midnight.AddHours(9), midnight.AddHours(13),
                "TAROM", 189);
         
            _repository.Setup(repository => repository.SearchAsync(
                    origin, destination, day, 25, 25, CancellationToken.None))
                .ReturnsAsync([row]);
            var query = new SearchSchedulesQuery("OTP", "LHR", day, Page: 2, PageSize: 25);

            // Act
            var schedules = await _service.SearchAsync(query, CancellationToken.None);

            // Assert
            var schedule = Assert.Single(schedules);
            var expected = new ScheduleSearchResponse(
                Id: row.Id,
                FlightNumber: "RO021",
                OriginAirportCode: "OTP",
                DestinationAirportCode: "LHR",
                DepartureUtc: row.DepartureUtc,
                ArrivalUtc: row.ArrivalUtc,
                AirlineName: "TAROM",
                RemainingSeats: 189);

            Assert.Equal(expected, schedule);
        }

        [Theory]
        [InlineData("OT", "LHR", 1, 20, nameof(SearchSchedulesQuery.OriginAirportCode))]
        [InlineData("OTP", "LH", 1, 20, nameof(SearchSchedulesQuery.DestinationAirportCode))]
        [InlineData("OTP", "LHR", 0, 20, nameof(SearchSchedulesQuery.Page))]
        [InlineData("OTP", "LHR", int.MaxValue, 100, nameof(SearchSchedulesQuery.Page))]
        [InlineData("OTP", "LHR", 1, 101, nameof(SearchSchedulesQuery.PageSize))]
        public async Task SearchAsync_InvalidQuery_ThrowsFieldValidationBeforeReading(
            string origin, string destination, int page, int pageSize, string invalidProperty)
        {
            // Arrange
            var query = new SearchSchedulesQuery(origin, destination, Page: page, PageSize: pageSize);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => _service.SearchAsync(query, default));

            // Assert
            var error = Assert.Single(exception.Errors)
            ;
            Assert.Equal(invalidProperty, error.PropertyName);
            _repository.Verify(repository => repository.SearchAsync(
                It.IsAny<IataAirportCode>(), It.IsAny<IataAirportCode>(), It.IsAny<DateOnly>(),
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(1)]
        public async Task UpdateAsync_OnlyDepartureChanges_SavesUtcTime(int hours)
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var aircraft = CreateAircraft(Guid.NewGuid());
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var arrival = departure.AddHours(3);
            var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, arrival);
            var newDeparture = departure.AddHours(hours).ToOffset(TimeSpan.FromHours(2));
            var command = new UpdateScheduleCommand(schedule.Id, aircraft.Id, newDeparture, arrival);
            _repository.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, cancellation.Token)).ReturnsAsync(schedule);

            // Act
            var result = await _service.UpdateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            Assert.True(newDeparture.ToUniversalTime().EqualsExact(schedule.DepartureUtc));
            Assert.Equal(arrival, schedule.ArrivalUtc);
            Assert.Equal(hours > 0 ? ScheduleStatus.Delayed : ScheduleStatus.OnTime, schedule.ScheduleStatus);
            _aircraft.Verify(repo => repo.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(work => work.SaveChangesAsync(cancellation.Token), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_SameInstantsWithDifferentOffsets_DoesNotSave()
        {
            // Arrange
            var aircraft = CreateAircraft(Guid.NewGuid());
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(3));
            var offset = TimeSpan.FromHours(2);
            var command = new UpdateScheduleCommand(schedule.Id, aircraft.Id,
                schedule.DepartureUtc.ToOffset(offset), schedule.ArrivalUtc.ToOffset(offset));
            _repository.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, CancellationToken.None)).ReturnsAsync(schedule);

            // Act
            var result = await _service.UpdateAsync(command, CancellationToken.None);

            // Assert
            Assert.True(result.IsSuccess);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UpdateAsync_ArrivalEqualsDeparture_ThrowsFieldValidationBeforeLoading()
        {
            // Arrange
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var command = new UpdateScheduleCommand(Guid.NewGuid(), Guid.NewGuid(), departure, departure);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => _service.UpdateAsync(command, CancellationToken.None));

            // Assert
            var error = Assert.Single(exception.Errors);
            Assert.Equal(nameof(UpdateScheduleCommand.Arrival), error.PropertyName);
            _repository.Verify(repo => repo.GetTrackedByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task UpdateAsync_MissingReference_ReturnsNotFoundWithoutSaving(bool scheduleExists)
        {
            // Arrange
            var aircraft = CreateAircraft(Guid.NewGuid());
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(3));
            var command = new UpdateScheduleCommand(schedule.Id, Guid.NewGuid(), departure, schedule.ArrivalUtc);
            _repository.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, CancellationToken.None))
                .ReturnsAsync(scheduleExists ? schedule : null);
            _aircraft.Setup(repo => repo.GetByIdAsync(command.AircraftId, CancellationToken.None))
                .ReturnsAsync((Aircraft?)null);

            // Act
            var result = await _service.UpdateAsync(command, CancellationToken.None);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(scheduleExists ? AircraftErrors.NotFound : ScheduleErrors.NotFound, result.Error);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task UpdateAsync_ChangingAircraft_OnlyAssignsAnAvailableReplacement(bool hasConflict)
        {
            var aircraft = CreateAircraft(Guid.NewGuid());
            var replacement = CreateAircraft(aircraft.AirlineCodeId);
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(3));
            var command = new UpdateScheduleCommand(schedule.Id, replacement.Id, departure, schedule.ArrivalUtc);
            var token = CancellationToken.None;
            _repository.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, token)).ReturnsAsync(schedule);
            _aircraft.Setup(repo => repo.GetByIdAsync(replacement.Id, token)).ReturnsAsync(replacement);
            _repository.Setup(repo => repo.HasAircraftConflictAsync(
                    replacement.Id, command.Departure, command.Arrival, schedule.Id, token))
                .ReturnsAsync(hasConflict);

            var result = await _service.UpdateAsync(command, token);

            if (hasConflict)
            {
                Assert.Equal(ScheduleErrors.AircraftScheduleConflict, result.Error);
                Assert.Equal(aircraft.Id, schedule.AircraftId);
                _unitOfWork.Verify(work => work.SaveChangesAsync(token), Times.Never);
            }
            else
            {
                Assert.True(result.IsSuccess);
                Assert.Equal(replacement.Id, schedule.AircraftId);
                _unitOfWork.Verify(work => work.SaveChangesAsync(token), Times.Once);
            }
        }

        [Fact]
        public async Task UpdateAsync_ConcurrentWrite_ReturnsConflict()
        {
            // Arrange
            var aircraft = CreateAircraft(Guid.NewGuid());
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(3));
            var command = new UpdateScheduleCommand(schedule.Id, aircraft.Id, departure, departure.AddHours(4));
            _repository.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, CancellationToken.None)).ReturnsAsync(schedule);
            _unitOfWork.Setup(work => work.SaveChangesAsync(CancellationToken.None))
                .ThrowsAsync(new ScheduleConcurrencyException(new InvalidOperationException()));

            // Act
            var result = await _service.UpdateAsync(command, CancellationToken.None);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(ScheduleErrors.ConcurrentModification, result.Error);
        }

        [Fact]
        public async Task DeleteAsync_ExistingSchedule_RemovesAndSaves()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var aircraft = CreateAircraft(Guid.NewGuid());
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(3));
            _repository.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, cancellation.Token)).ReturnsAsync(schedule);

            // Act
            var result = await _service.DeleteAsync(schedule.Id, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            _repository.Verify(repo => repo.Remove(schedule), Times.Once);
            _unitOfWork.Verify(work => work.SaveChangesAsync(cancellation.Token), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_MissingSchedule_ReturnsNotFoundWithoutSaving()
        {
            // Arrange
            var id = Guid.NewGuid();
            _repository.Setup(repo => repo.GetTrackedByIdAsync(id, CancellationToken.None))
                .ReturnsAsync((FlightSchedule?)null);

            // Act
            var result = await _service.DeleteAsync(id, CancellationToken.None);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(ScheduleErrors.NotFound, result.Error);
            _repository.Verify(repo => repo.Remove(It.IsAny<FlightSchedule>()), Times.Never);
            _unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task DeleteAsync_ExpectedSaveFailure_ReturnsConflict(bool hasBookings)
        {
            // Arrange
            var aircraft = CreateAircraft(Guid.NewGuid());
            var departure = new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero);
            var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(3));
            var cause = new InvalidOperationException();
            Exception exception = hasBookings
                ? new ScheduleHasBookingsException(cause)
                : new ScheduleConcurrencyException(cause);
            _repository.Setup(repo => repo.GetTrackedByIdAsync(schedule.Id, CancellationToken.None)).ReturnsAsync(schedule);
            _unitOfWork.Setup(work => work.SaveChangesAsync(CancellationToken.None)).ThrowsAsync(exception);

            // Act
            var result = await _service.DeleteAsync(schedule.Id, CancellationToken.None);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(hasBookings ? ScheduleErrors.HasBookings : ScheduleErrors.ConcurrentModification, result.Error);
        }

        private static Flight CreateFlight()
        {
            Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));
            Assert.True(FlightNumber.TryCreate(airlineCode, "021", out var number));
            Assert.True(IataAirportCode.TryCreate("OTP", out var origin));
            Assert.True(IataAirportCode.TryCreate("LHR", out var destination));
            
            return new Flight(Guid.NewGuid(), number, origin, destination);
        }

        private static Aircraft CreateAircraft(Guid airlineId)
        {
            Assert.True(IataAircraftCode.TryCreate("738", out var code));
            Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));
            
            return new Aircraft("Boeing 737-800", code, airlineId, tailNumber, 189);
        }
    }
}
