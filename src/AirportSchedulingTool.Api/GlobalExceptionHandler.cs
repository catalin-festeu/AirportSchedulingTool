using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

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

            var (status, title) = exception switch
            {
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
            };

            httpContext.Response.StatusCode = status;

            await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = httpContext.Response.StatusCode == 500 
                       ? "An unexpected error occurred."
                       : exception.Message  
            }, cancellationToken);

            return true;
        }
    }
}
