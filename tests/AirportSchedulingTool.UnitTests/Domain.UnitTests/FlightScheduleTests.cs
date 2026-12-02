using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.Exceptions;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests;

public class FlightScheduleTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_ArrivalAtOrBeforeDeparture_ThrowsDomainException(int arrivalOffsetHours)
    {
        // Arrange
        var aircraft = CreateAircraft(189);
        var flightId = Guid.NewGuid();
        var departure = DateTimeOffset.UtcNow.AddDays(30);
        var arrival = departure.AddHours(arrivalOffsetHours);

        // Act
        Action act = () => new FlightSchedule(flightId, aircraft, departure, arrival);

        // Assert
        Assert.Throws<DomainException>(act);
    }

    [Fact]
    public void Constructor_TimesWithNonUtcOffset_StoresSameInstantsInUtc()
    {
        // Arrange
        var aircraft = CreateAircraft(189);
        var departure = DateTimeOffset.UtcNow.AddDays(30).ToOffset(TimeSpan.FromHours(2));
        var arrival = departure.AddHours(3).ToOffset(TimeSpan.FromHours(1));

        // Act
        var schedule = new FlightSchedule(Guid.NewGuid(), aircraft, departure, arrival);

        // Assert
        Assert.Equal(departure, schedule.DepartureUtc);
        Assert.Equal(TimeSpan.Zero, schedule.DepartureUtc.Offset);
        Assert.Equal(arrival, schedule.ArrivalUtc);
        Assert.Equal(TimeSpan.Zero, schedule.ArrivalUtc.Offset);
    }

    [Fact]
    public void Constructor_AssignedAircraft_UsesCapacityForInitialInventory()
    {
        // Arrange
        var aircraft = CreateAircraft(189);

        // Act
        var schedule = CreateSchedule(aircraft);

        // Assert
        Assert.Equal(aircraft.SeatCapacity, schedule.TotalSeats);
        Assert.Equal(aircraft.SeatCapacity, schedule.RemainingSeats);
    }

    [Fact]
    public void ChangeAircraft_ReplacementAircraft_UpdatesAssignmentAndInventory()
    {
        // Arrange
        var schedule = CreateSchedule(CreateAircraft(189));
        var replacement = CreateAircraft(150, "YR-DEF");

        // Act
        schedule.ChangeAircraft(replacement);

        // Assert
        Assert.Equal(replacement.SeatCapacity, schedule.TotalSeats);
        Assert.Equal(replacement.SeatCapacity, schedule.RemainingSeats);
        Assert.Equal(replacement.Id, schedule.AircraftId);
    }

    [Fact]
    public void Reschedule_LaterTimes_UpdatesTimesAndMarksDelayed()
    {
        // Arrange
        var schedule = CreateSchedule(CreateAircraft(189));
        var departure = schedule.DepartureUtc.AddHours(2);
        var arrival = schedule.ArrivalUtc.AddHours(2);

        // Act
        schedule.Reschedule(departure, arrival);

        // Assert
        Assert.Equal(departure, schedule.DepartureUtc);
        Assert.Equal(arrival, schedule.ArrivalUtc);
        Assert.Equal(ScheduleStatus.Delayed, schedule.ScheduleStatus);
    }

    [Fact]
    public void Cancel_ScheduledFlight_SetsStatusToCanceled()
    {
        // Arrange
        var schedule = CreateSchedule(CreateAircraft(189));

        // Act
        schedule.Cancel();

        // Assert
        Assert.Equal(ScheduleStatus.Canceled, schedule.ScheduleStatus);
    }

    private static FlightSchedule CreateSchedule(Aircraft aircraft)
    {
        var departure = DateTimeOffset.UtcNow.AddDays(30);
        return new FlightSchedule(Guid.NewGuid(), aircraft, departure, departure.AddHours(2));
    }

    private static Aircraft CreateAircraft(int seatCapacity, string registration = "YR-ABC")
    {
        Assert.True(IataAircraftCode.TryCreate("738", out var code));
        Assert.True(TailNumber.TryCreate(registration, out var tailNumber));
        return new Aircraft("Boeing 737-800", code!, Guid.NewGuid(), tailNumber!, seatCapacity);
    }
}
