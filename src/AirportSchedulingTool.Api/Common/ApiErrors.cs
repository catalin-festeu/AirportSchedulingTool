using AirportSchedulingTool.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace AirportSchedulingTool.Api.Common
{
    public static class ApiErrors
    {
        public static ActionResult ErrorTranslation(Error error)
        {
            var status = error.Kind switch
            {
                ErrorKind.NotFound => StatusCodes.Status404NotFound,
                ErrorKind.Conflict => StatusCodes.Status409Conflict,
                _ => throw new InvalidOperationException($"Unhandled application error kind {error.Kind}.")
            };

            var problem = TypedResults.Problem(
                statusCode: status,
                detail: error.Message,
                extensions: new Dictionary<string, object?> { ["code"] = error.Code }).ProblemDetails;

            return new ObjectResult(problem) { StatusCode = status };
        }
    }
}
