using AirportSchedulingTool.Application.Commands;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
    {
        public CreateBookingCommandValidator()
        {
            RuleFor(command => command.ScheduleId).NotEmpty();
            RuleFor(command => command.Quantity).GreaterThan(0);
        }
    }
}
