namespace AirportSchedulingTool.Application.Commands
{
    public sealed record CreateFlightCommand(
        Guid AirlineId,
        string FlightNumberDigits,
        string OriginAirportCode,
        string DestinationAirportCode);
}
