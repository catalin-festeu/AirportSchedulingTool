using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Application.Errors
{
    public static class AirlineErrors
    {
        public static readonly Error CodeAlreadyExists = new(
            "Airline.CodeAlreadyExists", ErrorKind.Conflict, "An airline with this code already exists.");

        public static readonly Error NotFound = new(
            "Airline.NotFound", ErrorKind.NotFound, "The specified airline was not found.");
    }
}
