namespace AirportSchedulingTool.Application.Commands
{
    public record CreateFlightCommand(
        Guid AirlineId,
        string FlightNumberDigits,
        string OriginAirportCode,
        string DestinationAirportCode);
}
