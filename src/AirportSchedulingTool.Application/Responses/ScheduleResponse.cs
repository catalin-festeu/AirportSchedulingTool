namespace AirportSchedulingTool.Application.Responses
{
    public sealed record ScheduleResponse(
        Guid Id,
        Guid FlightId,
        string FlightNumber,
        string OriginAirportCode,
        string DestinationAirportCode,
        DateTimeOffset DepartureUtc,
        DateTimeOffset ArrivalUtc,
        Guid AirlineId,
        string AirlineCode,
        string AirlineName,
        Guid AircraftId,
        string AircraftModel,
        int RemainingSeats);
}
