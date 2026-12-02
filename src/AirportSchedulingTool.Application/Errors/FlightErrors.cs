using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Application.Errors
{
    public static class FlightErrors
    {
        public static readonly Error NotFound = new(
            "Flight.NotFound", ErrorKind.NotFound, "The specified flight was not found.");
    }
}
