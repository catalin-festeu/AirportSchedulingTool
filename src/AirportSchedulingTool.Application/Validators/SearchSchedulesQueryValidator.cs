using AirportSchedulingTool.Application.Queries;
using FluentValidation;

namespace AirportSchedulingTool.Application.Validators
{
    public class SearchSchedulesQueryValidator : AbstractValidator<SearchSchedulesQuery>
    {
        public SearchSchedulesQueryValidator()
        {
            RuleFor(query => query.OriginAirportCode).NotEmpty();
            RuleFor(query => query.DestinationAirportCode).NotEmpty();
            RuleFor(query => query.Page)
                .Cascade(CascadeMode.Stop)
                .GreaterThan(0)
                .Must((query, _) => query.Offset <= int.MaxValue)
                .WithMessage("Page is too large for the requested page size.");
            RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        }
    }
}
