namespace AirportSchedulingTool.Application.Queries
{
    public record SearchSchedulesQuery(
        string OriginAirportCode,
        string DestinationAirportCode,
        DateOnly? DepartureDate = null,
        int Page = 1,
        int PageSize = 20)
    {
        public int Offset => (Page - 1) * PageSize;
    }
}
