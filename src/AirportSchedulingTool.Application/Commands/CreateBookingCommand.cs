namespace AirportSchedulingTool.Application.Commands
{
    public record CreateBookingCommand(Guid ScheduleId, int Quantity);
}
