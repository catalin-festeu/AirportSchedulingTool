namespace AirportSchedulingTool.Application.Commands
{
    public record CreateAircraftCommand(
        Guid AirlineId,
        string Model,
        string AircraftCode,
        string TailNumber,
        int SeatCapacity);
}
