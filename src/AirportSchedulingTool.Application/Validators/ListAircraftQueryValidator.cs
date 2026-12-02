using AirportSchedulingTool.Application.Queries;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public sealed class ListAircraftQueryValidator : AbstractValidator<ListAircraftQuery>
    {
        public ListAircraftQueryValidator()
        {
            RuleFor(query => query.MinimumSeatCapacity).GreaterThan(0);
        }
    }
}
