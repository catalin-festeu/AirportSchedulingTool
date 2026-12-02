using AirportSchedulingTool.Application.Commands;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public sealed class CreateAircraftCommandValidator : AbstractValidator<CreateAircraftCommand>
    {
        public CreateAircraftCommandValidator()
        {
            RuleFor(command => command.AirlineId).NotEmpty();
            RuleFor(command => command.Model)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .Must(model => !model.Contains('\0'))
                .WithMessage("Aircraft model must not contain a NUL character.");
            RuleFor(command => command.SeatCapacity).GreaterThan(0);
            RuleFor(command => command.AircraftCode).NotEmpty();
            RuleFor(command => command.TailNumber).NotEmpty();
        }
    }
}
