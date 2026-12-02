using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Application.Errors
{
    public static class BookingErrors
    {
        public static readonly Error NotFound = new(
            "Booking.NotFound", ErrorKind.NotFound, "The specified booking was not found.");

        public static readonly Error ScheduleUnavailable = new(
            "Booking.ScheduleUnavailable", ErrorKind.Conflict, "The schedule is canceled or has already departed.");

        public static readonly Error InsufficientSeats = new(
            "Booking.InsufficientSeats", ErrorKind.Conflict, "There are not enough seats remaining.");

        public static readonly Error ConfirmationCodeConflict = new(
            "Booking.ConfirmationCodeConflict", ErrorKind.Conflict, "The confirmation code is already in use.");
    }
}
