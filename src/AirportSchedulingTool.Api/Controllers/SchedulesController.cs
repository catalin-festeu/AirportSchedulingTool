using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Api.Common;
using AirportSchedulingTool.Api.Requests;
using AirportSchedulingTool.Application.Queries;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace AirportSchedulingTool.Api.Controllers
{
    [ApiController]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
    [Route("api/schedules")]
    public class SchedulesController(ScheduleService service) : ControllerBase
    {
        [HttpPost]
        [ProducesResponseType<Guid>(StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<ActionResult<Guid>> Create(
            [FromBody] CreateScheduleCommand command,
             CancellationToken cancellationToken)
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

            return CreatedAtAction(nameof(GetById), 
                new { id = result.Value }, result.Value);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<IActionResult> Update(
            [FromRoute] Guid id, [FromBody] UpdateScheduleRequest request, CancellationToken cancellationToken)
        {
            var command = new UpdateScheduleCommand(id, request.AircraftId, request.Departure, request.Arrival);
            var result = await service.UpdateAsync(command, cancellationToken);
            if (result.IsFailure)
            {
                var error = result.Error;
                return Problem(
                    statusCode: ApiErrors.StatusCodeFor(error.Kind),
                    detail: error.Message,
                    extensions: new Dictionary<string, object?> { ["code"] = error.Code });
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
        public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken cancellationToken)
        {
            var result = await service.DeleteAsync(id, cancellationToken);
            if (result.IsFailure)
            {
                var error = result.Error;
                return Problem(
                    statusCode: ApiErrors.StatusCodeFor(error.Kind),
                    detail: error.Message,
                    extensions: new Dictionary<string, object?> { ["code"] = error.Code });
            }

            return NoContent();
        }

        [HttpGet("{id}")]
        [ProducesResponseType<ScheduleResponse>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<ScheduleResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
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
        [ProducesResponseType<List<ScheduleSearchResponse>>(StatusCodes.Status200OK, "application/json")]
        public async Task<ActionResult<List<ScheduleSearchResponse>>> Search(
            [FromQuery] SearchSchedulesQuery query,
             CancellationToken cancellationToken)
        {
            return Ok(await service.SearchAsync(query, cancellationToken));
        }
    }
}
