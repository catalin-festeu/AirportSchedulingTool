namespace AirportSchedulingTool.Application.Exceptions
{
    public sealed class DuplicateAircraftTailNumberException(Exception innerException)
        : Exception("An aircraft with this tail number already exists.", innerException)
    {
    }
}
