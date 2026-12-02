using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Common.Results;
using AirportSchedulingTool.Application.Common.Validation;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace AirportSchedulingTool.Application.Services
{
    public class FlightService(
        IFlightRepository repository,
        IAirlineRepository airlineRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateFlightCommand> validator,
        ILogger<FlightService> logger)
    {
        public async Task<Result<FlightResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var flight = await repository.GetByIdAsync(id, cancellationToken);
            return flight is null
                ? Result<FlightResponse>.Failure(FlightErrors.NotFound)
                : Result<FlightResponse>.Success(ToResponse(flight));
        }

        public async Task<Result<FlightResponse>> CreateAsync(
            CreateFlightCommand command, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(command, cancellationToken);

            var origin = IataCodeParser.ParseAirportCode(command.OriginAirportCode, nameof(command.OriginAirportCode));
            var destination = IataCodeParser.ParseAirportCode(command.DestinationAirportCode, nameof(command.DestinationAirportCode));

            var airline = await airlineRepository.GetByIdAsync(command.AirlineId, cancellationToken);

            if (airline is null)
            {
                return Result<FlightResponse>.Failure(AirlineErrors.NotFound);
            }

            if (!FlightNumber.TryCreate(airline.Code, command.FlightNumberDigits, out var flightNumber))
            {
                throw new ValidationException([new ValidationFailure(
                    nameof(command.FlightNumberDigits), "Enter the three digits of the flight number.")]);
            }

            var flight = new Flight(airline.Id, flightNumber, origin, destination);
            await repository.AddAsync(flight, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Created flight {FlightId} for airline {AirlineId}", flight.Id, airline.Id);

            return Result<FlightResponse>.Success(ToResponse(flight));
        }

        private static FlightResponse ToResponse(Flight flight)
        {
            return new FlightResponse(flight.Id, flight.AirlineId, flight.FlightNumber.Value,
                flight.OriginAirportCode.Value, flight.DestinationAirportCode.Value);
        }
    }
}
