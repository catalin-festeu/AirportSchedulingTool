using AirportSchedulingTool.Application.Responses.ReadModels;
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
using Microsoft.Extensions.Logging;

namespace AirportSchedulingTool.Application.Services
{
    public class ScheduleService(
        IScheduleRepository repository,
        IFlightRepository flightRepository,
        IAircraftRepository aircraftRepository,
        IUnitOfWork unitOfWork,
        ITransactionManager transactionManager,
        IValidator<CreateScheduleCommand> createValidator,
        IValidator<UpdateScheduleCommand> updateValidator,
        IValidator<SearchSchedulesQuery> searchValidator,
        ILogger<ScheduleService> logger)
    {
        public async Task<Result<Guid>> CreateAsync(CreateScheduleCommand command, CancellationToken cancellationToken)
        {
            await createValidator.ValidateAndThrowAsync(command, cancellationToken);

            try
            {
                await using var transaction = await transactionManager.BeginSerializableAsync(cancellationToken);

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

                if (await repository.HasAircraftConflictAsync(
                        aircraft.Id, command.Departure, command.Arrival, null, cancellationToken))
                {
                    return Result<Guid>.Failure(ScheduleErrors.AircraftScheduleConflict);
                }

                var schedule = new FlightSchedule(flight.Id, aircraft, command.Departure, command.Arrival);

                await repository.AddAsync(schedule, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                logger.LogInformation("Created schedule {ScheduleId} for flight {FlightId} with aircraft {AircraftId}",
                    schedule.Id, flight.Id, aircraft.Id);

                return Result<Guid>.Success(schedule.Id);
            }
            catch (Exception exception) when (exception is ScheduleConcurrencyException ||
                                               transactionManager.IsSerializationFailure(exception))
            {
                return Result<Guid>.Failure(ScheduleErrors.ConcurrentModification);
            }
        }

        public async Task<Result> UpdateAsync(UpdateScheduleCommand command, CancellationToken cancellationToken)
        {
            await updateValidator.ValidateAndThrowAsync(command, cancellationToken);

            try
            {
                await using var transaction = await transactionManager.BeginSerializableAsync(cancellationToken);

                var schedule = await repository.GetTrackedByIdAsync(command.Id, cancellationToken);
                if (schedule is null)
                {
                    return Result.Failure(ScheduleErrors.NotFound);
                }

                var aircraftChanged = schedule.AircraftId != command.AircraftId;
                var timesChanged = schedule.DepartureUtc != command.Departure || schedule.ArrivalUtc != command.Arrival;

                if (!aircraftChanged && !timesChanged)
                {
                    return Result.Success();
                }

                async Task<bool> HasAircraftConflictAsync() =>
                    schedule.ScheduleStatus != ScheduleStatus.Canceled &&
                    await repository.HasAircraftConflictAsync(
                        command.AircraftId, command.Departure, command.Arrival, schedule.Id, cancellationToken);

                if (aircraftChanged)
                {
                    var replacementAircraft = await aircraftRepository.GetByIdAsync(command.AircraftId, cancellationToken);
                    if (replacementAircraft is null)
                    {
                        return Result.Failure(AircraftErrors.NotFound);
                    }

                    if (!schedule.CanChangeAircraft(replacementAircraft))
                    {
                        return Result.Failure(ScheduleErrors.InsufficientAircraftCapacity);
                    }

                    if (await HasAircraftConflictAsync())
                    {
                        return Result.Failure(ScheduleErrors.AircraftScheduleConflict);
                    }

                    schedule.ChangeAircraft(replacementAircraft);
                }
                else if (await HasAircraftConflictAsync())
                {
                    return Result.Failure(ScheduleErrors.AircraftScheduleConflict);
                }

                if (timesChanged)
                {
                    schedule.Reschedule(command.Departure, command.Arrival);
                }

                await unitOfWork.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                logger.LogInformation("Updated schedule {ScheduleId} with aircraft {AircraftId}",
                    schedule.Id, schedule.AircraftId);

                return Result.Success();
            }
            catch (Exception exception) when (exception is ScheduleConcurrencyException ||
                                               transactionManager.IsSerializationFailure(exception))
            {
                return Result.Failure(ScheduleErrors.ConcurrentModification);
            }
        }

        public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken)
        {
            var schedule = await repository.GetTrackedByIdAsync(id, cancellationToken);
            if (schedule is null)
            {
                return Result.Failure(ScheduleErrors.NotFound);
            }

            repository.Remove(schedule);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (ScheduleHasBookingsException)
            {
                return Result.Failure(ScheduleErrors.HasBookings);
            }
            catch (ScheduleConcurrencyException)
            {
                return Result.Failure(ScheduleErrors.ConcurrentModification);
            }

            logger.LogInformation("Deleted schedule {ScheduleId}", id);
            return Result.Success();
        }

        public async Task<Result<ScheduleResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var row = await repository.GetByIdAsync(id, cancellationToken);
            return row is null
                ? Result<ScheduleResponse>.Failure(ScheduleErrors.NotFound)
                : Result<ScheduleResponse>.Success(ToDetailResponse(row));
        }

        public async Task<List<ScheduleSearchResponse>> SearchAsync(
            SearchSchedulesQuery query, CancellationToken cancellationToken)
        {
            await searchValidator.ValidateAndThrowAsync(query, cancellationToken);

            var origin = IataCodeParser.ParseAirportCode(query.OriginAirportCode, nameof(query.OriginAirportCode));

            var destination = IataCodeParser.ParseAirportCode(query.DestinationAirportCode, nameof(query.DestinationAirportCode));

            var departureDate = query.DepartureDate ?? DateOnly.FromDateTime(DateTime.UtcNow);

            var schedules = await repository.SearchAsync(
                origin, destination, departureDate, checked((int)query.Offset), query.PageSize, cancellationToken);

            return schedules.Select(ToSearchResponse).ToList();
        }

        private static ScheduleResponse ToDetailResponse(ScheduleDetailRow row)
        {
            return new ScheduleResponse(
                row.Id, row.FlightId, row.FlightNumber.Value, row.OriginAirportCode.Value,
                row.DestinationAirportCode.Value, row.DepartureUtc, row.ArrivalUtc,
                row.AirlineId, row.AirlineCode.Value, row.AirlineName, row.AircraftId, row.AircraftModel, row.RemainingSeats);
        }

        private static ScheduleSearchResponse ToSearchResponse(ScheduleSearchRow row)
        {
            return new ScheduleSearchResponse(
                row.Id, row.FlightNumber.Value, row.OriginAirportCode.Value, row.DestinationAirportCode.Value,
                row.DepartureUtc, row.ArrivalUtc, row.AirlineName, row.RemainingSeats);
        }
    }
}
