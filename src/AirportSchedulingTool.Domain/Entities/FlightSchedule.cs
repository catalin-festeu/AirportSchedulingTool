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

            var movedLater = departureUtc > DepartureUtc || arrivalUtc > ArrivalUtc;
            DepartureUtc = departureUtc.ToUniversalTime();
            ArrivalUtc = arrivalUtc.ToUniversalTime();

            if (movedLater && ScheduleStatus != ScheduleStatus.Canceled)
            {
                ScheduleStatus = ScheduleStatus.Delayed;
            }
        }

        public bool CanReserveSeats(int quantity)
        {
            return quantity > 0 && quantity <= RemainingSeats;
        }

        public void ReserveSeats(int quantity)
        {
            if (!CanReserveSeats(quantity))
            {
                throw new DomainException("The reservation quantity must be positive and fit the remaining seats.");
            }

            RemainingSeats -= quantity;
        }

        public bool CanChangeAircraft(Aircraft aircraft)
        {
            return aircraft.SeatCapacity >= TotalSeats - RemainingSeats;
        }

        public void ChangeAircraft(Aircraft aircraft)
        {
            if (!CanChangeAircraft(aircraft))
            {
                throw new DomainException("The replacement aircraft cannot accommodate the occupied seats.");
            }

            var occupiedSeats = TotalSeats - RemainingSeats;
            TotalSeats = aircraft.SeatCapacity;
            RemainingSeats = TotalSeats - occupiedSeats;
            AircraftId = aircraft.Id;
        }
    }
}
