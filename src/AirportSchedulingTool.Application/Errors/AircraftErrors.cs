using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Application.Errors
{
    public static class AircraftErrors
    {
        public static readonly Error TailNumberAlreadyExists = new(
            "Aircraft.TailNumberAlreadyExists", ErrorKind.Conflict, "An aircraft with this tail number already exists.");
    }
}
