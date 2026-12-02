using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Common.Results;
using AirportSchedulingTool.Application.Common.Validation;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Application.Queries;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace AirportSchedulingTool.Application.Services
{
    public class AircraftService(
        IAircraftRepository repository,
        IAirlineRepository airlineRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateAircraftCommand> createValidator,
        IValidator<ListAircraftQuery> listValidator,
        ILogger<AircraftService> logger)
    {
        public async Task<Result<AircraftResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var aircraft = await repository.GetByIdAsync(id, cancellationToken);
            if (aircraft is null)
            {
                return Result<AircraftResponse>.Failure(AircraftErrors.NotFound);
            }

            var airline = await airlineRepository.GetByIdAsync(aircraft.AirlineCodeId, cancellationToken);
            return airline is null
                ? Result<AircraftResponse>.Failure(AirlineErrors.NotFound)
                : Result<AircraftResponse>.Success(ToResponse(aircraft, airline));
        }

        public async Task<Result<AircraftResponse>> CreateAsync(
            CreateAircraftCommand command, CancellationToken cancellationToken)
        {
            await createValidator.ValidateAndThrowAsync(command, cancellationToken);

            var aircraftCode = IataCodeParser.ParseAircraftCode(command.AircraftCode, nameof(command.AircraftCode));

            if (!TailNumber.TryCreate(command.TailNumber, out var tailNumber))
            {
                throw new ValidationException([new ValidationFailure(nameof(command.TailNumber), "Enter a valid aircraft tail number.")]);
            }

            var airline = await airlineRepository.GetByIdAsync(command.AirlineId, cancellationToken);
            if (airline is null)
            {
                return Result<AircraftResponse>.Failure(AirlineErrors.NotFound);
            }

            var aircraft = new Aircraft(command.Model, aircraftCode, airline.Id, tailNumber, command.SeatCapacity);
            await repository.AddAsync(aircraft, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateAircraftTailNumberException)
            {
                return Result<AircraftResponse>.Failure(AircraftErrors.TailNumberAlreadyExists);
            }

            logger.LogInformation("Created aircraft {AircraftId} for airline {AirlineId}", aircraft.Id, airline.Id);

            return Result<AircraftResponse>.Success(ToResponse(aircraft, airline));
        }

        public async Task<List<AircraftResponse>> ListAsync(ListAircraftQuery query, CancellationToken cancellationToken)
        {
            await listValidator.ValidateAndThrowAsync(query, cancellationToken);

            var aircraft = await repository.ListAsync(query.MinimumSeatCapacity, cancellationToken);
            return aircraft.Select(item => ToResponse(item.Aircraft, item.Airline)).ToList();
        }

        private static AircraftResponse ToResponse(Aircraft aircraft, Airline airline)
        {
            return new AircraftResponse(
                aircraft.Id, aircraft.Model, aircraft.AircraftCode.Value, aircraft.TailNumber.Value,
                aircraft.SeatCapacity, airline.Id, airline.Code.Value, airline.Name);
        }
    }
}
