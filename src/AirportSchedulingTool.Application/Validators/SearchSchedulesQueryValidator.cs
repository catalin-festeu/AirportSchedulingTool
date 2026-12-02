using AirportSchedulingTool.Application.Queries;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public sealed class SearchSchedulesQueryValidator : AbstractValidator<SearchSchedulesQuery>
    {
        public SearchSchedulesQueryValidator()
        {
            RuleFor(query => query.OriginAirportCode).NotEmpty();
            RuleFor(query => query.DestinationAirportCode).NotEmpty();
            RuleFor(query => query.Page).GreaterThan(0);
            RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        }
    }
}
