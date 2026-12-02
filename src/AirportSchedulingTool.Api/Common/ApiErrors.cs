using AirportSchedulingTool.Application.Common.Results;

namespace AirportSchedulingTool.Api.Common
{
    public static class ApiErrors
    {
        public static int StatusCodeFor(ErrorKind kind)
        {
            return kind switch
            {
                ErrorKind.NotFound => StatusCodes.Status404NotFound,
                ErrorKind.Conflict => StatusCodes.Status409Conflict,
                _ => throw new InvalidOperationException($"Unhandled application error kind {kind}.")
            };
        }
    }
}
