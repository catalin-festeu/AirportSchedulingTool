using AirportSchedulingTool.Application.Commands;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public class UpdateScheduleCommandValidator : AbstractValidator<UpdateScheduleCommand>
    {
        public UpdateScheduleCommandValidator()
        {
            RuleFor(command => command.Id).NotEmpty();
            RuleFor(command => command.AircraftId).NotEmpty();
            RuleFor(command => command.Departure).NotEmpty();
            RuleFor(command => command.Arrival)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .GreaterThan(command => command.Departure)
                .WithMessage("Arrival must be later than departure.");
        }
    }
}
