using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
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
    public class FlightServiceTests
    {
        private readonly Mock<IFlightRepository> _repository;
        private readonly Mock<IAirlineRepository> _airlineRepository;
        private readonly Mock<IUnitOfWork> _unitOfWork;
        private readonly Mock<ILogger<FlightService>> _logger;
        private readonly FlightService _service;

        public FlightServiceTests()
        {
            _repository = new Mock<IFlightRepository>();
            _airlineRepository = new Mock<IAirlineRepository>();
            _unitOfWork = new Mock<IUnitOfWork>();
            _logger = new Mock<ILogger<FlightService>>();
            _service = new FlightService(_repository.Object, _airlineRepository.Object, _unitOfWork.Object,
                new CreateFlightCommandValidator(), _logger.Object);
        }

        [Fact]
        public async Task CreateAsync_ExistingAirline_SavesAndReturnsFullFlightNumber()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var airline = CreateAirline();
            var command = new CreateFlightCommand(airline.Id, " 021 ", " OTP ", " LHR ");
            _airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, cancellation.Token)).ReturnsAsync(airline);
            _unitOfWork.Setup(work => work.SaveChangesAsync(cancellation.Token)).Returns(Task.CompletedTask);

            // Act
            var result = await _service.CreateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
           
            var response = result.Value;
            
            var expected = new FlightResponse(
                Id: response.Id,
                AirlineId: airline.Id,
                FlightNumber: "RO021",
                OriginAirportCode: "OTP",
                DestinationAirportCode: "LHR");

            Assert.Equal(expected, response);
            
            _airlineRepository.Verify(value => value.GetByIdAsync(airline.Id, cancellation.Token), Times.Once);
            _repository.Verify(value => value.AddAsync(It.Is<Flight>(flight =>
                flight.Id == response.Id && flight.AirlineId == airline.Id && flight.FlightNumber.Value == response.FlightNumber), cancellation.Token),
                Times.Once);
            _unitOfWork.Verify(value => value.SaveChangesAsync(cancellation.Token), Times.Once);
        }

        [Theory]
        [InlineData("021", "OTP", " OTP ", nameof(CreateFlightCommand.DestinationAirportCode))]
        [InlineData("021", "OT", "LHR", nameof(CreateFlightCommand.OriginAirportCode))]
        [InlineData("021", "OTP", "LH", nameof(CreateFlightCommand.DestinationAirportCode))]
        [InlineData("ABC", "OTP", "LHR", nameof(CreateFlightCommand.FlightNumberDigits))]
        public async Task CreateAsync_InvalidCommand_ThrowsFieldValidationBeforeWriting(
            string digits, string origin, string destination, string invalidProperty)
        {
            // Arrange
            var airline = CreateAirline();
            var command = new CreateFlightCommand(airline.Id, digits, origin, destination);
            _airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(airline);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(command, default));

            // Assert
            var error = Assert.Single(exception.Errors);
            Assert.Equal(invalidProperty, error.PropertyName);
            _repository.Verify(value => value.AddAsync(It.IsAny<Flight>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_MissingAirline_ReturnsNotFoundWithoutWriting()
        {
            // Arrange
            var airlineId = Guid.NewGuid();
            _airlineRepository.Setup(value => value.GetByIdAsync(airlineId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Airline?)null);
            var command = new CreateFlightCommand(airlineId, "021", "OTP", "LHR");

            // Act
            var result = await _service.CreateAsync(command, default);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AirlineErrors.NotFound, result.Error);
            _repository.Verify(value => value.AddAsync(It.IsAny<Flight>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_UnexpectedSaveFailure_PropagatesException()
        {
            // Arrange
            var airline = CreateAirline();
            _airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(airline);
            var saveFailure = new InvalidOperationException("Save failed.");
            _unitOfWork.Setup(value => value.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(saveFailure);
            var command = new CreateFlightCommand(airline.Id, "021", "OTP", "LHR");

            // Act
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => _service.CreateAsync(command, default));

            // Assert
            Assert.Same(saveFailure, exception);
        }

        private static Airline CreateAirline()
        {
            Assert.True(IataAirlineCode.TryCreate("RO", out var code));
            return new Airline(code, "Tarom");
        }
    }
}
