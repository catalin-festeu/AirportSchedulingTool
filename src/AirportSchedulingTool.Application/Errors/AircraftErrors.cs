using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Application.Errors
{
    public static class AircraftErrors
    {
        public static readonly Error NotFound = new(
            "Aircraft.NotFound", ErrorKind.NotFound, "The specified aircraft was not found.");

        public static readonly Error TailNumberAlreadyExists = new(
            "Aircraft.TailNumberAlreadyExists", ErrorKind.Conflict, "An aircraft with this tail number already exists.");
    }
}
