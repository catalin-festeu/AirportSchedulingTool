namespace AirportSchedulingTool.Application.Exceptions
{
    public sealed class DuplicateAirlineCodeException(Exception innerException)
        : Exception("An airline with this code already exists.", innerException)
    {
    }
}
