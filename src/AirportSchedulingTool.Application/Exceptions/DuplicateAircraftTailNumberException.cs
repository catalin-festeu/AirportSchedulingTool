namespace AirportSchedulingTool.Application.Exceptions
{
    public class DuplicateAircraftTailNumberException(Exception innerException)
        : Exception("An aircraft with this tail number already exists.", innerException)
    {
    }
}
