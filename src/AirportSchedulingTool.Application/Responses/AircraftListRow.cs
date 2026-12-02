using AirportSchedulingTool.Domain.Entities;

namespace AirportSchedulingTool.Application.Responses.ReadModels
{
    public sealed record AircraftListRow(Aircraft Aircraft, Airline Airline);
}
