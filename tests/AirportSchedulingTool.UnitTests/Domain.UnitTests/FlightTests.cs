using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.Exceptions;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests;

public class FlightTests
{
    [Fact]
    public void Constructor_SameAirportAtBothEnds_ThrowsDomainException()
    {
        // Arrange
        Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));
        Assert.True(FlightNumber.TryCreate(airlineCode, "123", out var flightNumber));
        Assert.True(IataAirportCode.TryCreate("OTP", out var origin));
        Assert.True(IataAirportCode.TryCreate("OTP", out var destination));
        var airlineId = Guid.NewGuid();

        // Act & Assert
        Assert.Throws<DomainException>(
            () => new Flight(airlineId, flightNumber!, origin!, destination!));
    }
}
