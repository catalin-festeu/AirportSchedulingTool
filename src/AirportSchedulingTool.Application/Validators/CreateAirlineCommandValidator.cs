using AirportSchedulingTool.Application.Commands;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public sealed class CreateAirlineCommandValidator : AbstractValidator<CreateAirlineCommand>
    {
        public CreateAirlineCommandValidator()
        {
            RuleFor(command => command.Code).NotEmpty();
            RuleFor(command => command.Name)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .Must(name => !name.Contains('\0'))
                .WithMessage("Airline name must not contain a NUL character.");
        }
    }
}
