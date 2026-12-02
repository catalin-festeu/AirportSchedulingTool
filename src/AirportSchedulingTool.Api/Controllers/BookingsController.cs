using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Api.Common;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace AirportSchedulingTool.Api.Controllers
{
    [ApiController]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    [Route("api/bookings")]
    public class BookingsController(BookingService service) : ControllerBase
    {
        [HttpPost]
        [ProducesResponseType<BookingResponse>(StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<ActionResult<BookingResponse>> Create(
            [FromBody] CreateBookingCommand command, CancellationToken cancellationToken)
        {
            var result = await service.CreateAsync(command, cancellationToken);

            if (result.IsFailure)
            {
                var error = result.Error;
                return Problem(
                    statusCode: ApiErrors.StatusCodeFor(error.Kind),
                    detail: error.Message,
                    extensions: new Dictionary<string, object?> { ["code"] = error.Code });
            }

            return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
        }

        [HttpGet("{id}")]
        [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<BookingResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
        {
            var result = await service.GetByIdAsync(id, cancellationToken);
            if (result.IsFailure)
            {
                var error = result.Error;
                return Problem(
                    statusCode: ApiErrors.StatusCodeFor(error.Kind),
                    detail: error.Message,
                    extensions: new Dictionary<string, object?> { ["code"] = error.Code });
            }

            return Ok(result.Value);
        }
    }
}
