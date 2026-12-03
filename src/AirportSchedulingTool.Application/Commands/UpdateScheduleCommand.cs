namespace AirportSchedulingTool.Application.Commands
{
    public record UpdateScheduleCommand(
        Guid Id, Guid AircraftId, DateTimeOffset Departure, DateTimeOffset Arrival);
}
