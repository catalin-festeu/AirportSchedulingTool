namespace AirportSchedulingTool.Application.Responses
{
    public sealed record BookingResponse(Guid Id, Guid ScheduleId, int Quantity, string ConfirmationCode);
}
