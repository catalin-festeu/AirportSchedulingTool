namespace AirportSchedulingTool.Application.Commands
{
    public record CreateScheduleCommand(
        Guid FlightId, Guid AircraftId, DateTimeOffset Departure, DateTimeOffset Arrival);
}
