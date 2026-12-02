namespace AirportSchedulingTool.Application.Queries
{
    public sealed record SearchSchedulesQuery(
        string OriginAirportCode,
        string DestinationAirportCode,
        DateOnly? DepartureDate = null,
        int Page = 1,
        int PageSize = 20);
}
