using AirportSchedulingTool.Application.Responses.ReadModels;
using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AirportSchedulingTool.Infrastructure.Repositories
{
    public class ScheduleRepository(AirportDbContext dbContext) : IScheduleRepository
    {
        public async Task AddAsync(FlightSchedule schedule, CancellationToken cancellationToken)
        {
            await dbContext.FlightSchedules.AddAsync(schedule, cancellationToken);
        }

        public void Remove(FlightSchedule schedule)
        {
            dbContext.FlightSchedules.Remove(schedule);
        }

        public async Task<FlightSchedule?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return await dbContext.FlightSchedules.AsTracking()
                .FirstOrDefaultAsync(schedule => schedule.Id == id, cancellationToken);
        }

        public async Task<ScheduleDetailRow?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var query = from schedule in dbContext.FlightSchedules
                        join flight in dbContext.Flights on schedule.FlightId equals flight.Id
                        join airline in dbContext.Airlines on flight.AirlineId equals airline.Id
                        join aircraft in dbContext.Aircraft on schedule.AircraftId equals aircraft.Id
                        where schedule.Id == id
                        select new ScheduleDetailRow(
                            Id: schedule.Id,
                            FlightId: flight.Id,
                            FlightNumber: flight.FlightNumber,
                            OriginAirportCode: flight.OriginAirportCode,
                            DestinationAirportCode: flight.DestinationAirportCode,
                            DepartureUtc: schedule.DepartureUtc,
                            ArrivalUtc: schedule.ArrivalUtc,
                            AirlineId: airline.Id,
                            AirlineCode: airline.Code,
                            AirlineName: airline.Name,
                            AircraftId: aircraft.Id,
                            AircraftModel: aircraft.Model,
                            RemainingSeats: schedule.RemainingSeats);

            return await query.FirstOrDefaultAsync(cancellationToken);
        }

        public Task<bool> HasAircraftConflictAsync(
            Guid aircraftId,
            DateTimeOffset departure,
            DateTimeOffset arrival,
            Guid? excludedScheduleId,
            CancellationToken cancellationToken)
        {
            const int turnaroundMinutes = 30;
            var departureUtc = departure.ToUniversalTime();
            var arrivalUtc = arrival.ToUniversalTime();

            var schedules = dbContext.FlightSchedules.Where(schedule =>
                schedule.AircraftId == aircraftId && schedule.ScheduleStatus != ScheduleStatus.Canceled);

            if (excludedScheduleId is Guid id)
            {
                schedules = schedules.Where(schedule => schedule.Id != id);
            }

            return schedules.AnyAsync(schedule =>
                schedule.DepartureUtc.AddMinutes(-turnaroundMinutes) < arrivalUtc &&
                departureUtc < schedule.ArrivalUtc.AddMinutes(turnaroundMinutes),
                cancellationToken);
        }

        public async Task<List<ScheduleSearchRow>> SearchAsync(
            IataAirportCode origin,
            IataAirportCode destination,
            DateOnly departureDate,
            int offset,
            int pageSize,
            CancellationToken cancellationToken)
        {
            var startUtc = new DateTimeOffset(departureDate, TimeOnly.MinValue, TimeSpan.Zero);
            var schedules = dbContext.FlightSchedules
                                     .Where(schedule => schedule.DepartureUtc >= startUtc);

            if (departureDate < DateOnly.MaxValue)
            {
                var nextDayUtc = startUtc.AddDays(1);
                schedules = schedules.Where(schedule => schedule.DepartureUtc < nextDayUtc);
            }

            var query = from schedule in schedules
                        join flight in dbContext.Flights on schedule.FlightId equals flight.Id
                        join airline in dbContext.Airlines on flight.AirlineId equals airline.Id
                        where flight.OriginAirportCode == origin && flight.DestinationAirportCode == destination
                        orderby schedule.DepartureUtc, schedule.Id
                        select new ScheduleSearchRow(
                            Id: schedule.Id,
                            FlightNumber: flight.FlightNumber,
                            OriginAirportCode: flight.OriginAirportCode,
                            DestinationAirportCode: flight.DestinationAirportCode,
                            DepartureUtc: schedule.DepartureUtc,
                            ArrivalUtc: schedule.ArrivalUtc,
                            AirlineName: airline.Name,
                            RemainingSeats: schedule.RemainingSeats);

            return await query.Skip(offset).Take(pageSize).ToListAsync(cancellationToken);
        }
    }
}
