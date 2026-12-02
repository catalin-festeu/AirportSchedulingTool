using AirportSchedulingTool.Application.Abstractions;
using AirportSchedulingTool.Application.Commands;
using AirportSchedulingTool.Application.Common.Results;
using AirportSchedulingTool.Application.Common.Validation;
using AirportSchedulingTool.Application.Errors;
using AirportSchedulingTool.Application.Exceptions;
using AirportSchedulingTool.Application.Responses;
using AirportSchedulingTool.Domain.Entities;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace AirportSchedulingTool.Application.Services
{
    public class AirlineService(
        IAirlineRepository repository,
        IUnitOfWork unitOfWork,
        IValidator<CreateAirlineCommand> validator,
        ILogger<AirlineService> logger)
    {
        public async Task<Result<AirlineResponse>> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            var airline = await repository.GetByIdAsync(id, cancellationToken);
            return airline is null
                ? Result<AirlineResponse>.Failure(AirlineErrors.NotFound)
                : Result<AirlineResponse>.Success(ToResponse(airline));
        }

        public async Task<Result<AirlineResponse>> CreateAsync(
            CreateAirlineCommand command, CancellationToken cancellationToken)
        {
            await validator.ValidateAndThrowAsync(command, cancellationToken);

            var code = IataCodeParser.ParseAirlineCode(command.Code, nameof(command.Code));

            var airline = new Airline(code, command.Name);
            await repository.AddAsync(airline, cancellationToken);

            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (DuplicateAirlineCodeException)
            {
                return Result<AirlineResponse>.Failure(AirlineErrors.CodeAlreadyExists);
            }

            logger.LogInformation("Created airline {AirlineId} with code {AirlineCode}", airline.Id, code.Value);

            return Result<AirlineResponse>.Success(ToResponse(airline));
        }

        public async Task<List<AirlineResponse>> ListAsync(CancellationToken cancellationToken)
        {
            var airlines = await repository.ListAsync(cancellationToken);
            return airlines.ConvertAll(ToResponse);
        }

        private static AirlineResponse ToResponse(Airline airline)
        {
            return new AirlineResponse(airline.Id, airline.Code.Value, airline.Name);
        }
    }
}
