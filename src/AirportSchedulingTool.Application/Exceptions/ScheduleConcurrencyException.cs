namespace AirportSchedulingTool.Application.Exceptions
{
    public sealed class ScheduleConcurrencyException(Exception innerException)
        : Exception("The schedule was modified concurrently.", innerException)
    {
    }
}
