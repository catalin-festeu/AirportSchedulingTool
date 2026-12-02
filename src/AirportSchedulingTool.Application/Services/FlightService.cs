using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Common.Results;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace AirportSchedulingTool.Application.Services
{
    public sealed class FlightService(
        IFlightRepository repository,
        IAirlineRepository airlineRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateFlightCommand> validator,
        ILogger<FlightService> logger)
    {
        public async Task<Result<FlightResponse>> CreateAsync(
            CreateFlightCommand command, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(command, cancellationToken);

            if (!IataAirportCode.TryCreate(command.OriginAirportCode, out var origin))
            {
                throw new ValidationException([
                    new ValidationFailure(nameof(command.OriginAirportCode), "Enter a valid IATA origin airport code.")
                ]);
            }

            if (!IataAirportCode.TryCreate(command.DestinationAirportCode, out var destination))
            {
                throw new ValidationException([
                    new ValidationFailure(nameof(command.DestinationAirportCode), "Enter a valid IATA destination airport code.")
                ]);
            }

            var airline = await airlineRepository.GetByIdAsync(command.AirlineId, cancellationToken);
            if (airline is null)
            {
                return Result<FlightResponse>.Failure(AirlineErrors.NotFound);
            }

            if (!FlightNumber.TryCreate(airline.Code, command.FlightNumberDigits, out var flightNumber))
            {
                throw new ValidationException([
                    new ValidationFailure(nameof(command.FlightNumberDigits), "Enter the three digits of the flight number.")
                ]);
            }

            var flight = new Flight(airline.Id, flightNumber, origin, destination);
            repository.Add(flight);
 
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Created flight {FlightId} for airline {AirlineId}", flight.Id, airline.Id);

            return Result<FlightResponse>.Success(
                new FlightResponse(
                    flight.Id,
                    flight.AirlineId,
                    flight.FlightNumber.Value,
                    flight.OriginAirportCode.Value,
                    flight.DestinationAirportCode.Value
             ));
        }
    }
}
