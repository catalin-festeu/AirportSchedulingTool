namespace AirportSchedulingTool.Application.Responses
{
    public sealed record ScheduleSearchResponse(
        Guid Id,
        string FlightNumber,
        string OriginAirportCode,
        string DestinationAirportCode,
        DateTimeOffset DepartureUtc,
        DateTimeOffset ArrivalUtc,
        string AirlineName,
        int RemainingSeats);
}
