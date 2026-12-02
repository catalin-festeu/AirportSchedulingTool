using AirportSchedulingTool.Domain.Exceptions;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Domain.Entities
{
    public class Booking
    {
        public Guid Id { get; private set; }
        public Guid FlightScheduleId { get; private set; }
        public int Quantity { get; private set; }
        public string ConfirmationCode { get; private set; } = string.Empty;
        public BookingStatus BookingStatus { get; private set; } 
        public Booking(
            Guid flightScheduleId,
            int quantity,
            string confirmationCode)
        {
            if (flightScheduleId == Guid.Empty)
                throw new ArgumentException("Booking must be done on a valid FlightSchedule");
            
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
            ArgumentException.ThrowIfNullOrWhiteSpace(confirmationCode);

            Id = Guid.CreateVersion7();
            FlightScheduleId = flightScheduleId;
            Quantity = quantity;
            ConfirmationCode = confirmationCode;
            BookingStatus = BookingStatus.Active;
        }

        public void Cancel()
        {
            if (BookingStatus == BookingStatus.Canceled)
            {
                throw new DomainException("Cannot cancel an already canceled booking");
            }
            BookingStatus = BookingStatus.Canceled;
        }
    }
}
