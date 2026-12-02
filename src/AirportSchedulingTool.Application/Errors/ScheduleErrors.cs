using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Application.Errors
{
    public static class ScheduleErrors
    {
        public static readonly Error NotFound = new(
            "Schedule.NotFound", ErrorKind.NotFound, "The specified schedule was not found.");
    }
}
