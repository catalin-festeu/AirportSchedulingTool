using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace AirportSchedulingTool.Api
{
    public class GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger): IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext, 
            Exception exception, 
            CancellationToken cancellationToken)
        {
            if (exception is ValidationException validationException)
            {
                var errors = validationException.Errors
                    .GroupBy(failure => failure.PropertyName)
                    .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

                await Results.ValidationProblem(errors).ExecuteAsync(httpContext);
                return true;
            }

            logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

            await Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "An unexpected error occurred").ExecuteAsync(httpContext);

            return true;
        }
    }
}
