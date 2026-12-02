namespace AirportSchedulingTool.Application.Commands
{
    public sealed record CreateAircraftCommand(
        Guid AirlineId,
        string Model,
        string AircraftCode,
        string TailNumber,
        int SeatCapacity);
}
