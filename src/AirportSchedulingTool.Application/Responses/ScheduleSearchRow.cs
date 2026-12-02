using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.Application.Responses.ReadModels
{
    public record ScheduleSearchRow(
        Guid Id,
        Guid FlightId,
        FlightNumber FlightNumber,
        IataAirportCode OriginAirportCode,
        IataAirportCode DestinationAirportCode,
        DateTimeOffset DepartureUtc,
        DateTimeOffset ArrivalUtc,
        Guid AirlineId,
        IataAirlineCode AirlineCode,
        string AirlineName,
        Guid AircraftId,
        string AircraftModel,
        int RemainingSeats);
}
