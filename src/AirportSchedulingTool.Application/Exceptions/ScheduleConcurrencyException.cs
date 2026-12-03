namespace AirportSchedulingTool.Application.Exceptions
{
    public class ScheduleConcurrencyException(Exception innerException)
        : Exception("The schedule was modified concurrently.", innerException)
    {
    }
}
