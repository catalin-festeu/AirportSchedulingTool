namespace AirportSchedulingTool.Application.Responses
{
    public sealed record FlightResponse(
        Guid Id,
        Guid AirlineId,
        string FlightNumber,
        string OriginAirportCode,
        string DestinationAirportCode);
}
