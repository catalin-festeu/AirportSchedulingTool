namespace AirportSchedulingTool.Application.Commands
{
    public sealed record UpdateScheduleCommand(
        Guid Id, Guid AircraftId, DateTimeOffset Departure, DateTimeOffset Arrival);
}
