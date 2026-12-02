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
        private readonly Mock<IAircraftRepository> repository;
        private readonly Mock<IAirlineRepository> airlineRepository;
        private readonly Mock<IUnitOfWork> unitOfWork;
        private readonly AircraftService service;

        public AircraftServiceTests()
        {
            repository = new Mock<IAircraftRepository>();
            airlineRepository = new Mock<IAirlineRepository>();
            unitOfWork = new Mock<IUnitOfWork>();
            var logger = new Mock<ILogger<AircraftService>>();
            service = new AircraftService(repository.Object, airlineRepository.Object, unitOfWork.Object,
                new CreateAircraftCommandValidator(), new ListAircraftQueryValidator(), logger.Object);
        }

        [Fact]
        public async Task CreateAsync_ExistingAirline_SavesAndReturnsAircraftWithAirlineDetails()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var airline = CreateAirline();
            var command = new CreateAircraftCommand(airline.Id, "Boeing 737-800", "738", " yr-abc ", 189);
            airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, cancellation.Token)).ReturnsAsync(airline);
            unitOfWork.Setup(work => work.SaveChangesAsync(cancellation.Token)).Returns(Task.CompletedTask);

            // Act
            var result = await service.CreateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            var response = result.Value;
            Assert.Equal(new AircraftResponse(
                response.Id, "Boeing 737-800", "738", "YR-ABC", 189, airline.Id, "RO", "TAROM"), response);
            airlineRepository.Verify(value => value.GetByIdAsync(airline.Id, cancellation.Token), Times.Once);
            repository.Verify(value => value.Add(It.Is<Aircraft>(aircraft =>
                aircraft.Id == response.Id && aircraft.AirlineCodeId == airline.Id)), Times.Once);
            unitOfWork.Verify(value => value.SaveChangesAsync(cancellation.Token), Times.Once);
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
            var exception = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(command, default));

            // Assert
            Assert.Equal(invalidProperty, Assert.Single(exception.Errors).PropertyName);
            repository.Verify(value => value.Add(It.IsAny<Aircraft>()), Times.Never);
            unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_MissingAirline_ReturnsNotFoundWithoutWriting()
        {
            // Arrange
            var airlineId = Guid.NewGuid();
            airlineRepository.Setup(value => value.GetByIdAsync(airlineId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Airline?)null);
            var command = new CreateAircraftCommand(airlineId, "Boeing 737-800", "738", "YR-ABC", 189);

            // Act
            var result = await service.CreateAsync(command, default);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AirlineErrors.NotFound, result.Error);
            repository.Verify(value => value.Add(It.IsAny<Aircraft>()), Times.Never);
            unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_DuplicateTailNumberDuringSave_ReturnsConflict()
        {
            // Arrange
            var airline = CreateAirline();
            airlineRepository.Setup(value => value.GetByIdAsync(airline.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(airline);
            unitOfWork.Setup(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DuplicateAircraftTailNumberException(new InvalidOperationException()));
            var command = new CreateAircraftCommand(airline.Id, "Boeing 737-800", "738", "YR-ABC", 189);

            // Act
            var result = await service.CreateAsync(command, default);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AircraftErrors.TailNumberAlreadyExists, result.Error);
            unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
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
            repository.Setup(value => value.ListAsync(189, cancellation.Token)).ReturnsAsync([(aircraft, airline)]);

            // Act
            var responses = await service.ListAsync(new ListAircraftQuery(189), cancellation.Token);

            // Assert
            Assert.Equal(new AircraftResponse(
                aircraft.Id, "Boeing 737-800", "738", "YR-ABC", 189, airline.Id, "RO", "TAROM"),
                Assert.Single(responses));
            repository.Verify(value => value.ListAsync(189, cancellation.Token), Times.Once);
        }

        [Fact]
        public async Task ListAsync_FilterOmittedAndNoAircraft_ReturnsEmptyList()
        {
            // Arrange
            repository.Setup(value => value.ListAsync(null, It.IsAny<CancellationToken>())).ReturnsAsync([]);

            // Act
            var responses = await service.ListAsync(new ListAircraftQuery(), default);

            // Assert
            Assert.Empty(responses);
            repository.Verify(value => value.ListAsync(null, It.IsAny<CancellationToken>()), Times.Once);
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
                () => service.ListAsync(query, default));

            // Assert
            Assert.Equal(nameof(ListAircraftQuery.MinimumSeatCapacity), Assert.Single(exception.Errors).PropertyName);
            repository.Verify(value => value.ListAsync(It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        private static Airline CreateAirline()
        {
            Assert.True(IataAirlineCode.TryCreate("RO", out var code));
            return new Airline(code, "Tarom");
        }
    }
}
