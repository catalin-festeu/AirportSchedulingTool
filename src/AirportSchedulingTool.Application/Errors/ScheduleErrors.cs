using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Application.Errors
{
    public static class ScheduleErrors
    {
        public static readonly Error NotFound = new(
            "Schedule.NotFound", ErrorKind.NotFound, "The specified schedule was not found.");

        public static readonly Error InsufficientAircraftCapacity = new(
            "Schedule.InsufficientAircraftCapacity", ErrorKind.Conflict,
            "The replacement aircraft cannot accommodate the occupied seats.");

        public static readonly Error AircraftScheduleConflict = new(
            "Schedule.AircraftScheduleConflict", ErrorKind.Conflict,
            "The aircraft needs at least 30 minutes between assignments.");

        public static readonly Error HasBookings = new(
            "Schedule.HasBookings", ErrorKind.Conflict, "A schedule referenced by bookings cannot be deleted.");

        public static readonly Error ConcurrentModification = new(
            "Schedule.ConcurrentModification", ErrorKind.Conflict,
            "The schedule changed during the request. Fetch the latest schedule and try again.");
    }
}
