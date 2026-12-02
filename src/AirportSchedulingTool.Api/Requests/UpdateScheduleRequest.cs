namespace AirportSchedulingTool.Api.Requests
{
    public sealed record UpdateScheduleRequest(Guid AircraftId, DateTimeOffset Departure, DateTimeOffset Arrival);
}
