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

        public async Task<ScheduleSearchRow?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var query = from schedule in dbContext.FlightSchedules
                        join flight in dbContext.Flights on schedule.FlightId equals flight.Id
                        join airline in dbContext.Airlines on flight.AirlineId equals airline.Id
                        join aircraft in dbContext.Aircraft on schedule.AircraftId equals aircraft.Id
                        where schedule.Id == id
                        select new ScheduleSearchRow(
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

        public async Task<List<ScheduleSearchRow>> SearchAsync(
            IataAirportCode origin,
            IataAirportCode destination,
            DateTimeOffset fromInclusive,
            DateTimeOffset? toExclusive,
            int offset,
            int pageSize,
            CancellationToken cancellationToken)
        {
            var schedules = dbContext.FlightSchedules
                .Where(schedule => schedule.DepartureUtc >= fromInclusive);

            if (toExclusive is DateTimeOffset end)
            {
                schedules = schedules.Where(schedule => schedule.DepartureUtc < end);
            }

            var query = from schedule in schedules
                        join flight in dbContext.Flights on schedule.FlightId equals flight.Id
                        join airline in dbContext.Airlines on flight.AirlineId equals airline.Id
                        join aircraft in dbContext.Aircraft on schedule.AircraftId equals aircraft.Id
                        where flight.OriginAirportCode == origin && flight.DestinationAirportCode == destination
                        orderby schedule.DepartureUtc, schedule.Id
                        select new ScheduleSearchRow(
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

            return await query.Skip(offset).Take(pageSize).ToListAsync(cancellationToken);
        }
    }
}
