namespace AirportSchedulingTool.Application.Queries
{
    public record SearchSchedulesQuery(
        string OriginAirportCode,
        string DestinationAirportCode,
        DateOnly? DepartureDate = null,
        int Page = 1,
        int PageSize = 20)
    {
        internal long Offset => ((long)Page - 1) * PageSize;
    }
}
