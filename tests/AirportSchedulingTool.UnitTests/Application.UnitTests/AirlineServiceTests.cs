using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Exceptions;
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
    public class AirlineServiceTests
    {
        private readonly Mock<IAirlineRepository> repository;
        private readonly Mock<IUnitOfWork> unitOfWork;
        private readonly AirlineService service;

        public AirlineServiceTests()
        {
            repository = new Mock<IAirlineRepository>();
            unitOfWork = new Mock<IUnitOfWork>();
            var logger = new Mock<ILogger<AirlineService>>();
            service = new AirlineService(repository.Object, unitOfWork.Object, new CreateAirlineCommandValidator(), logger.Object);
        }

        [Fact]
        public async Task CreateAsync_ValidCommand_SavesAndReturnsNormalizedAirline()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            var command = new CreateAirlineCommand(" RO ", " Tarom ");
            unitOfWork.Setup(work => work.SaveChangesAsync(cancellation.Token)).Returns(Task.CompletedTask);

            // Act
            var result = await service.CreateAsync(command, cancellation.Token);

            // Assert
            Assert.True(result.IsSuccess);
            var response = result.Value;
            Assert.Equal("RO", response.Code);
            Assert.Equal("TAROM", response.Name);
            repository.Verify(value => value.AddAsync(It.Is<Airline>(airline =>
                airline.Id == response.Id && airline.Code.Value == response.Code && airline.Name == response.Name), cancellation.Token),
                Times.Once);
            unitOfWork.Verify(value => value.SaveChangesAsync(cancellation.Token), Times.Once);
        }

        [Theory]
        [InlineData("", "Tarom", nameof(CreateAirlineCommand.Code))]
        [InlineData("123", "Tarom", nameof(CreateAirlineCommand.Code))]
        [InlineData("RO", "Ta\0rom", nameof(CreateAirlineCommand.Name))]
        public async Task CreateAsync_InvalidCommand_ThrowsFieldValidationBeforeWriting(
            string code, string name, string invalidProperty)
        {
            // Arrange
            var command = new CreateAirlineCommand(code, name);

            // Act
            var exception = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(command, default));

            // Assert
            var error = Assert.Single(exception.Errors);
            Assert.Equal(invalidProperty, error.PropertyName);
            repository.Verify(value => value.AddAsync(It.IsAny<Airline>(), It.IsAny<CancellationToken>()), Times.Never);
            unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_DuplicateCodeDuringSave_ReturnsConflict()
        {
            // Arrange
            unitOfWork.Setup(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new DuplicateAirlineCodeException(new InvalidOperationException()));

            // Act
            var result = await service.CreateAsync(new CreateAirlineCommand("RO", "Tarom"), default);

            // Assert
            Assert.True(result.IsFailure);
            Assert.Equal(AirlineErrors.CodeAlreadyExists, result.Error);
            unitOfWork.Verify(value => value.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ListAsync_AirlineExists_ReturnsMappedResponse()
        {
            // Arrange
            using var cancellation = new CancellationTokenSource();
            Assert.True(IataAirlineCode.TryCreate("RO", out var code));
            var airline = new Airline(code, "Tarom");
            repository.Setup(value => value.ListAsync(cancellation.Token)).ReturnsAsync([airline]);

            // Act
            var responses = await service.ListAsync(cancellation.Token);

            // Assert
            var response = Assert.Single(responses);
            var expected = new AirlineResponse(
                Id: airline.Id,
                Code: "RO",
                Name: "TAROM");

            Assert.Equal(expected, response);
            repository.Verify(value => value.ListAsync(cancellation.Token), Times.Once);
        }

        [Fact]
        public async Task ListAsync_NoAirlines_ReturnsEmptyList()
        {
            // Arrange
            repository.Setup(value => value.ListAsync(It.IsAny<CancellationToken>())).ReturnsAsync([]);

            // Act
            var responses = await service.ListAsync(default);

            // Assert
            Assert.Empty(responses);
        }
    }
}
