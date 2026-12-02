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
    [Route("api/schedules")]
    public class SchedulesController(ScheduleService service) : ControllerBase
    {
        [HttpPost]
        [ProducesResponseType<Guid>(StatusCodes.Status201Created, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<Guid>> Create(
            [FromBody] CreateScheduleCommand command,
             CancellationToken cancellationToken)
        {
            var result = await service.CreateAsync(command, cancellationToken);

            if (result.IsFailure)
            {
                return ApiErrors.ErrorTranslation(result.Error);
            }

            return CreatedAtAction(nameof(GetById), 
                new { id = result.Value }, result.Value);
        }

        [HttpGet("{id}")]
        [ProducesResponseType<ScheduleResponse>(StatusCodes.Status200OK, "application/json")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
        public async Task<ActionResult<ScheduleResponse>> GetById([FromRoute] Guid id, CancellationToken cancellationToken)
        {
            var result = await service.GetByIdAsync(id, cancellationToken);
            if (result.IsFailure)
            {
                return ApiErrors.ErrorTranslation(result.Error);
            }

            return Ok(result.Value);
        }

        [HttpGet]
        [ProducesResponseType<List<ScheduleResponse>>(StatusCodes.Status200OK, "application/json")]
        public async Task<ActionResult<List<ScheduleResponse>>> Search(
            [FromQuery] SearchSchedulesQuery query,
             CancellationToken cancellationToken)
        {
            return Ok(await service.SearchAsync(query, cancellationToken));
        }
    }
}
