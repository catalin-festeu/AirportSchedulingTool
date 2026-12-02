using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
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
        private readonly Mock<ILogger<ScheduleService>> _logger;
        private readonly ScheduleService _service;

        public ScheduleServiceTests()
        {
            _repository = new Mock<IScheduleRepository>();
            _flights = new Mock<IFlightRepository>();
            _aircraft = new Mock<IAircraftRepository>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _logger = new Mock<ILogger<ScheduleService>>();
            _service = new ScheduleService(_repository.Object, _flights.Object, _aircraft.Object, _unitOfWork.Object,
                new CreateScheduleCommandValidator(), new SearchSchedulesQueryValidator(), _logger.Object);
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
            Assert.Equal(nameof(CreateScheduleCommand.Arrival), Assert.Single(exception.Errors).PropertyName);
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
                    It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset?>(), 0, 20, cancellation.Token))
                .ReturnsAsync([]);
            var beforeSearch = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);

            // Act
            var schedules = await _service.SearchAsync(new SearchSchedulesQuery(" OTP ", "LHR"), cancellation.Token);

            // Assert
            var afterSearch = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
            Assert.Empty(schedules);
            _repository.Verify(repository => repository.SearchAsync(
                It.Is<IataAirportCode>(code => code.Value == "OTP"), It.Is<IataAirportCode>(code => code.Value == "LHR"),
                It.Is<DateTimeOffset>(start => start == beforeSearch || start == afterSearch),
                It.Is<DateTimeOffset?>(end => end == beforeSearch.AddDays(1) || end == afterSearch.AddDays(1)),
                0, 20, cancellation.Token), Times.Once);
        }

        [Fact]
        public async Task SearchAsync_ExplicitDate_UsesFullUtcDayAndMapsThePage()
        {
            // Arrange
            var day = new DateOnly(2027, 1, 15);
            var midnight = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var nextMidnight = midnight.AddDays(1);
            Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));
            Assert.True(FlightNumber.TryCreate(airlineCode, "021", out var flightNumber));
            Assert.True(IataAirportCode.TryCreate("OTP", out var origin));
            Assert.True(IataAirportCode.TryCreate("LHR", out var destination));
            var row = new ScheduleSearchRow(
                Guid.NewGuid(), Guid.NewGuid(), flightNumber, origin, destination, midnight.AddHours(9), midnight.AddHours(13),
                Guid.NewGuid(), airlineCode, "TAROM", Guid.NewGuid(), "Boeing 737-800", 189);
            _repository.Setup(repository => repository.SearchAsync(
                    origin, destination, midnight, nextMidnight, 25, 25, CancellationToken.None))
                .ReturnsAsync([row]);
            var query = new SearchSchedulesQuery("OTP", "LHR", day, Page: 2, PageSize: 25);

            // Act
            var schedules = await _service.SearchAsync(query, CancellationToken.None);

            // Assert
            Assert.Equal(new ScheduleResponse(
                row.Id, row.FlightId, "RO021", "OTP", "LHR", row.DepartureUtc, row.ArrivalUtc,
                row.AirlineId, "RO", "TAROM", row.AircraftId, "Boeing 737-800", 189), Assert.Single(schedules));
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
            Assert.Equal(invalidProperty, Assert.Single(exception.Errors).PropertyName);
            _repository.Verify(repository => repository.SearchAsync(
                It.IsAny<IataAirportCode>(), It.IsAny<IataAirportCode>(), It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset?>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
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
