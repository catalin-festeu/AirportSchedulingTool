using AirportSchedulingTool.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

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

        public static ObjectResult ToProblem(Error error)
        {
            var statusCode = StatusCodeFor(error.Kind);
            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = ReasonPhrases.GetReasonPhrase(statusCode),
                Detail = error.Message
            };
            problemDetails.Extensions["code"] = error.Code;

            return new ObjectResult(problemDetails)
            {
                StatusCode = statusCode,
                ContentTypes = { "application/problem+json" }
            };
        }
    }
}
