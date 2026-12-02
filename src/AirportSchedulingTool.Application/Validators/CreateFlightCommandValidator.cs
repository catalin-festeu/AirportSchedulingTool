using AirportSchedulingTool.Application.Commands;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public sealed class CreateFlightCommandValidator : AbstractValidator<CreateFlightCommand>
    {
        public CreateFlightCommandValidator()
        {
            RuleFor(command => command.AirlineId).NotEmpty();
            RuleFor(command => command.FlightNumberDigits).NotEmpty();
            RuleFor(command => command.OriginAirportCode).NotEmpty();

            RuleFor(command => command.DestinationAirportCode)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .Must((command, destination) => !string.Equals(
                    command.OriginAirportCode?.Trim(), destination.Trim(), StringComparison.Ordinal))
                .WithMessage("Origin and destination airports must differ.");
        }
    }
}
