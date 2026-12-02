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
        private readonly Mock<IFlightRepository> repository;
        private readonly Mock<IAirlineRepository> airlineRepository;
        private readonly Mock<IUnitOfWork> unitOfWork;
        private readonly FlightService service;

        public FlightServiceTests()
        {
            repository = new Mock<IFlightRepository>();
            airlineRepository = new Mock<IAirlineRepository>();
            unitOfWork = new Mock<IUnitOfWork>();
            var logger = new Mock<ILogger<FlightService>>();
            service = new FlightService(repository.Object, airlineRepository.Object, unitOfWork.Object,
                new CreateFlightCommandValidator(), logger.Object);
        }

        [Fact]
        public async Task CreateAsync_ExistingAirline_SavesAndReturnsFullFlightNumber()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var airline = CreateAirline();
            var command = new CreateFlightCommand(airline.Id, " 021 ", " OTP ", " LHR ");
            airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, cancellation.Token)).ReturnsAsync(airline);
            unitOfWork.Setup(work => work.SaveChangesAsync(cancellation.Token)).Returns(Task.CompletedTask);

            // Act
            var result = await service.CreateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            var response = result.Value;
            Assert.Equal(new FlightResponse(response.Id, airline.Id, "RO021", "OTP", "LHR"), response);
            airlineRepository.Verify(value => value.GetByIdAsync(airline.Id, cancellation.Token), Times.Once);
            repository.Verify(value => value.Add(It.Is<Flight>(flight =>
                flight.Id == response.Id && flight.AirlineId == airline.Id && flight.FlightNumber.Value == response.FlightNumber)),
                Times.Once);
            unitOfWork.Verify(value => value.SaveChangesAsync(cancellation.Token), Times.Once);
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
            airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(airline);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(command, default));

            // Assert
            Assert.Equal(invalidProperty, Assert.Single(exception.Errors).PropertyName);
            repository.Verify(value => value.Add(It.IsAny<Flight>()), Times.Never);
            unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_MissingAirline_ReturnsNotFoundWithoutWriting()
        {
            // Arrange
            var airlineId = Guid.NewGuid();
            airlineRepository.Setup(value => value.GetByIdAsync(airlineId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Airline?)null);
            var command = new CreateFlightCommand(airlineId, "021", "OTP", "LHR");

            // Act
            var result = await service.CreateAsync(command, default);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AirlineErrors.NotFound, result.Error);
            repository.Verify(value => value.Add(It.IsAny<Flight>()), Times.Never);
            unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_UnexpectedSaveFailure_PropagatesException()
        {
            // Arrange
            var airline = CreateAirline();
            airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(airline);
            var saveFailure = new InvalidOperationException("Save failed.");
            unitOfWork.Setup(value => value.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(saveFailure);
            var command = new CreateFlightCommand(airline.Id, "021", "OTP", "LHR");

            // Act
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(command, default));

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
