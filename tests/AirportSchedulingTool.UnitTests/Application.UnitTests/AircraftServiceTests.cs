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
    public class AircraftServiceTests
    {
        private readonly Mock<IAircraftRepository> _repository;
        private readonly Mock<IAirlineRepository> _airlineRepository;
        private readonly Mock<IUnitOfWork> _unitOfWork;
        private readonly Mock<ILogger<AircraftService>> _logger;
        private readonly AircraftService _service;

        public AircraftServiceTests()
        {
            _repository = new Mock<IAircraftRepository>();
            _airlineRepository = new Mock<IAirlineRepository>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _logger = new Mock<ILogger<AircraftService>>();
            _service = new AircraftService(_repository.Object, _airlineRepository.Object, _unitOfWork.Object,
                new CreateAircraftCommandValidator(), new ListAircraftQueryValidator(), _logger.Object);
        }

        [Fact]
        public async Task CreateAsync_ExistingAirline_SavesAndReturnsAircraftWithAirlineDetails()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var airline = CreateAirline();
            var command = new CreateAircraftCommand(airline.Id, "Boeing 737-800", "738", " yr-abc ", 189);
            _airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, cancellation.Token)).ReturnsAsync(airline);
            _unitOfWork.Setup(work => work.SaveChangesAsync(cancellation.Token)).Returns(Task.CompletedTask);

            // Act
            var result = await _service.CreateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            var response = result.Value;
            var expected = new AircraftResponse(
                Id: response.Id,
                Model: "Boeing 737-800",
                AircraftCode: "738",
                TailNumber: "YR-ABC",
                SeatCapacity: 189,
                AirlineId: airline.Id,
                AirlineCode: "RO",
                AirlineName: "TAROM");

            Assert.Equal(expected, response);
            _airlineRepository.Verify(value => value.GetByIdAsync(airline.Id, cancellation.Token), Times.Once);
            _repository.Verify(value => value.AddAsync(It.Is<Aircraft>(aircraft =>
                aircraft.Id == response.Id && aircraft.AirlineCodeId == airline.Id), cancellation.Token), Times.Once);
            _unitOfWork.Verify(value => value.SaveChangesAsync(cancellation.Token), Times.Once);
        }

        [Theory]
        [InlineData(0, "738", "YR-ABC", nameof(CreateAircraftCommand.SeatCapacity))]
        [InlineData(-1, "738", "YR-ABC", nameof(CreateAircraftCommand.SeatCapacity))]
        [InlineData(189, "73", "YR-ABC", nameof(CreateAircraftCommand.AircraftCode))]
        [InlineData(189, "738", "YR ABC", nameof(CreateAircraftCommand.TailNumber))]
        public async Task CreateAsync_InvalidCommand_ThrowsFieldValidationBeforeWriting(
            int capacity, string aircraftCode, string tailNumber, string invalidProperty)
        {
            // Arrange
            var command = new CreateAircraftCommand(Guid.NewGuid(), "Boeing 737-800", aircraftCode, tailNumber, capacity);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(command, default));

            // Assert
            var error = Assert.Single(exception.Errors);
            Assert.Equal(invalidProperty, error.PropertyName);
            _repository.Verify(value => value.AddAsync(It.IsAny<Aircraft>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_MissingAirline_ReturnsNotFoundWithoutWriting()
        {
            // Arrange
            var airlineId = Guid.NewGuid();
            _airlineRepository.Setup(value => value.GetByIdAsync(airlineId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Airline?)null);
            var command = new CreateAircraftCommand(airlineId, "Boeing 737-800", "738", "YR-ABC", 189);

            // Act
            var result = await _service.CreateAsync(command, default);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AirlineErrors.NotFound, result.Error);
            _repository.Verify(value => value.AddAsync(It.IsAny<Aircraft>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_DuplicateTailNumberDuringSave_ReturnsConflict()
        {
            // Arrange
            var airline = CreateAirline();
            _airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(airline);
            _unitOfWork.Setup(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DuplicateAircraftTailNumberException(new InvalidOperationException()));
            var command = new CreateAircraftCommand(airline.Id, "Boeing 737-800", "738", "YR-ABC", 189);

            // Act
            var result = await _service.CreateAsync(command, default);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AircraftErrors.TailNumberAlreadyExists, result.Error);
            _unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ListAsync_MinimumCapacitySupplied_ForwardsFilterAndMapsAircraft()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var airline = CreateAirline();
            Assert.True(IataAircraftCode.TryCreate("738", out var code));
            Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));
            var aircraft = new Aircraft("Boeing 737-800", code, airline.Id, tailNumber, 189);
            _repository.Setup(value => value.ListAsync(189, cancellation.Token)).ReturnsAsync([new AircraftListRow(aircraft, airline)]);

            // Act
            var responses = await _service.ListAsync(new ListAircraftQuery(189), cancellation.Token);

            // Assert
            var response = Assert.Single(responses);
            var expected = new AircraftResponse(
                Id: aircraft.Id,
                Model: "Boeing 737-800",
                AircraftCode: "738",
                TailNumber: "YR-ABC",
                SeatCapacity: 189,
                AirlineId: airline.Id,
                AirlineCode: "RO",
                AirlineName: "TAROM");

            Assert.Equal(expected, response);
            _repository.Verify(value => value.ListAsync(189, cancellation.Token), Times.Once);
        }

        [Fact]
        public async Task ListAsync_FilterOmittedAndNoAircraft_ReturnsEmptyList()
        {
            // Arrange
            _repository.Setup(value => value.ListAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync([]);

            // Act
            var responses = await _service.ListAsync(new ListAircraftQuery(), default);

            // Assert
            Assert.Empty(responses);
            _repository.Verify(value => value.ListAsync(null, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task ListAsync_NonPositiveMinimum_ThrowsFieldValidationWithoutReading(int minimum)
        {
            // Arrange
            var query = new ListAircraftQuery(minimum);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(
                () => _service.ListAsync(query, default));

            // Assert
            var error = Assert.Single(exception.Errors);
            Assert.Equal(nameof(ListAircraftQuery.MinimumSeatCapacity), error.PropertyName);
            _repository.Verify(value => value.ListAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        private static Airline CreateAirline()
        {
            Assert.True(IataAirlineCode.TryCreate("RO", out var code));
            return new Airline(code, "Tarom");
        }
    }
}
