using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Api.Common;
using AirportSchedulingTool.Application.Queries;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace AirportSchedulingTool.Api.Controllers
{
    [ApiController]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    [Route("api/aircraft")]
    public class AircraftController(AircraftService service) : ControllerBase
    {
        [HttpPost]
        [ProducesResponseType<AircraftResponse>(StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<ActionResult<AircraftResponse>> Create(
            [FromBody] CreateAircraftCommand command, CancellationToken cancellationToken)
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
        [ProducesResponseType<AircraftResponse>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<AircraftResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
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

        [HttpGet]
        [ProducesResponseType<List<AircraftResponse>>(StatusCodes.Status200OK, "application/json")]
        public async Task<ActionResult<List<AircraftResponse>>> List(
            [FromQuery] ListAircraftQuery query, CancellationToken cancellationToken)
        {
            return Ok(await service.ListAsync(query, cancellationToken));
        }
    }
}
