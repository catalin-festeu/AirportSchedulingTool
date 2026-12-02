namespace AirportSchedulingTool.Application.Commands
{
    public sealed record CreateBookingCommand(Guid ScheduleId, int Quantity);
}
