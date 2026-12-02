using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Common.Results;
using AirportSchedulingTool.Application.Common.Validation;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Queries;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace AirportSchedulingTool.Application.Services
{
    public class ScheduleService(
        IScheduleRepository repository,
        IFlightRepository flightRepository,
        IAircraftRepository aircraftRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateScheduleCommand> createValidator,
        IValidator<SearchSchedulesQuery> searchValidator,
        ILogger<ScheduleService> logger)
    {
        public async Task<Result<Guid>> CreateAsync(CreateScheduleCommand command, CancellationToken cancellationToken)
        {
            await createValidator.ValidateAndThrowAsync(command, cancellationToken);

            var flight = await flightRepository.GetByIdAsync(command.FlightId, cancellationToken);
            if (flight is null)
            {
                return Result<Guid>.Failure(FlightErrors.NotFound);
            }

            var aircraft = await aircraftRepository.GetByIdAsync(command.AircraftId, cancellationToken);
            if (aircraft is null)
            {
                return Result<Guid>.Failure(AircraftErrors.NotFound);
            }

            var schedule = new FlightSchedule(flight.Id, aircraft, command.Departure, command.Arrival);

            await repository.AddAsync(schedule, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Created schedule {ScheduleId} for flight {FlightId} with aircraft {AircraftId}",
                schedule.Id, flight.Id, aircraft.Id);

            return Result<Guid>.Success(schedule.Id);
        }

        public async Task<Result<ScheduleResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var row = await repository.GetByIdAsync(id, cancellationToken);
            return row is null
                ? Result<ScheduleResponse>.Failure(ScheduleErrors.NotFound)
                : Result<ScheduleResponse>.Success(ToResponse(row));
        }

        public async Task<List<ScheduleResponse>> SearchAsync(
            SearchSchedulesQuery query, CancellationToken cancellationToken)
        {
            await searchValidator.ValidateAndThrowAsync(query, cancellationToken);

            var origin = IataCodeParser.ParseAirportCode(query.OriginAirportCode, nameof(query.OriginAirportCode));

            var destination = IataCodeParser.ParseAirportCode(query.DestinationAirportCode, nameof(query.DestinationAirportCode));

            var date = query.DepartureDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
            var fromInclusive = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

            DateTimeOffset? toExclusive = date == DateOnly.MaxValue ? null : fromInclusive.AddDays(1);

            var schedules = await repository.SearchAsync(
                origin,
                destination,
               fromInclusive,
                toExclusive, (int)query.Offset,
                 query.PageSize, cancellationToken);

            return schedules.Select(ToResponse).ToList();
        }

        private static ScheduleResponse ToResponse(ScheduleSearchRow row)
        {
            return new ScheduleResponse(
                row.Id, row.FlightId, row.FlightNumber.Value, row.OriginAirportCode.Value,
                row.DestinationAirportCode.Value, row.DepartureUtc, row.ArrivalUtc,
                row.AirlineId, row.AirlineCode.Value, row.AirlineName, row.AircraftId, row.AircraftModel, row.RemainingSeats);
        }
    }
}
