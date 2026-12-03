using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Api.Common;
using AirportSchedulingTool.Application.Common.Results;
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
                return ToProblem(result.Error);
            }

            return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
        }

        [HttpGet("{id}")]
        [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<BookingResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
        {
            var result = await service.GetByIdAsync(id, cancellationToken);
            return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
        }

        [HttpGet]
        [ProducesResponseType<BookingResponse>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<BookingResponse>> GetByConfirmationCode(
            [FromQuery] string confirmationCode, CancellationToken cancellationToken)
        {
            var result = await service.GetByConfirmationCodeAsync(confirmationCode, cancellationToken);
            return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
        }

        private ObjectResult ToProblem(Error error) =>
            Problem(
                statusCode: ApiErrors.StatusCodeFor(error.Kind),
                detail: error.Message,
                extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}
