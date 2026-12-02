namespace AirportSchedulingTool.Application.Responses
{
    public sealed record AircraftResponse(
        Guid Id,
        string Model,
        string AircraftCode,
        string TailNumber,
        int SeatCapacity,
        Guid AirlineId,
        string AirlineCode,
        string AirlineName);
}
