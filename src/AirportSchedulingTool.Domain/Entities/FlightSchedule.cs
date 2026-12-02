using AirportSchedulingTool.Domain.Exceptions;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Domain.Entities
{
    public class FlightSchedule
    {
        public Guid Id { get; private set; }
        public Guid FlightId { get; private set; }
        public Guid AircraftId { get; private set; }
        public DateTimeOffset DepartureUtc { get; private set; }
        public DateTimeOffset ArrivalUtc { get; private set; }
        public int TotalSeats { get; private set; }
        public int RemainingSeats { get; private set; }
        public ScheduleStatus ScheduleStatus { get; private set; }

        private FlightSchedule()
        {
        }

        public FlightSchedule(
            Guid flightId,
            Aircraft aircraft,
            DateTimeOffset departureUtc,
            DateTimeOffset arrivalUtc)
        {
            if (flightId == Guid.Empty)
            {
                throw new ArgumentException("Schedule must be based on a valid flight");
            }
            if (aircraft == null)
            {
                throw new ArgumentException("A valid aircraft must be assigned for a flight");
            }
            
            var startingDate = DateTimeOffset.UtcNow.AddDays(7);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(departureUtc, startingDate);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(arrivalUtc, startingDate);

            if(departureUtc >= arrivalUtc)
            {
                throw new DomainException("Arrival must be later than the departure");
            }

            Id = Guid.CreateVersion7();
            FlightId = flightId;
            AircraftId = aircraft.Id;
            DepartureUtc = departureUtc.ToUniversalTime();
            ArrivalUtc = arrivalUtc.ToUniversalTime();
            RemainingSeats = aircraft.SeatCapacity;
            TotalSeats = aircraft.SeatCapacity;
            ScheduleStatus = ScheduleStatus.OnTime;
        }

        public void Cancel()
        {
            if(ScheduleStatus != ScheduleStatus.Canceled)
                ScheduleStatus = ScheduleStatus.Canceled;
        }

        public void Reschedule(DateTimeOffset departureUtc, DateTimeOffset arrivalUtc)
        {

            if (departureUtc >= arrivalUtc)
            {
                throw new DomainException("Arrival must be later than the departure");
            }

            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(departureUtc, DepartureUtc);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(arrivalUtc, ArrivalUtc);

            DepartureUtc = departureUtc.ToUniversalTime();
            ArrivalUtc = arrivalUtc.ToUniversalTime();
            
            ScheduleStatus = ScheduleStatus.Delayed;
        }

        public void ChangeAircraft(Aircraft aircraft)
        {
            var occupiedSeats = TotalSeats - RemainingSeats;
            if (occupiedSeats > aircraft.SeatCapacity)
            {
                throw new DomainException("Assigned aircraft must be able to accommodate the already occupied seats for a schedule");
            }

            TotalSeats = aircraft.SeatCapacity;
            RemainingSeats = TotalSeats - occupiedSeats;
            AircraftId = aircraft.Id;
        }
    }
}
