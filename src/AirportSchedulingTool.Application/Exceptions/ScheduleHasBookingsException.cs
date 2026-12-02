namespace AirportSchedulingTool.Application.Exceptions
{
    public sealed class ScheduleHasBookingsException(Exception innerException)
        : Exception("The schedule is referenced by one or more bookings.", innerException)
    {
    }
}
