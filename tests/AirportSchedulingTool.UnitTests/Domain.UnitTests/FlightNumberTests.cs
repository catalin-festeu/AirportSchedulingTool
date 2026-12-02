using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests;

public class FlightNumberTests
{
    [Fact]
    public void TryCreate_AirlineAndPaddedDigits_PreservesLeadingZeros()
    {
        // Arrange
        Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));

        // Act
        var created = FlightNumber.TryCreate(airlineCode, " 007 ", out var flightNumber);

        // Assert
        Assert.True(created);
        Assert.Equal("RO007", flightNumber!.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("12")]
    [InlineData("1234")]
    [InlineData("A23")]
    public void TryCreate_InvalidDigits_ReturnsFalse(string? digits)
    {
        // Arrange
        Assert.True(IataAirlineCode.TryCreate("RO", out var airlineCode));

        // Act
        var created = FlightNumber.TryCreate(airlineCode, digits, out var flightNumber);

        // Assert
        Assert.False(created);
        Assert.Null(flightNumber);
    }

    [Fact]
    public void TryCreate_MissingAirline_ReturnsFalse()
    {
        // Arrange
        const string digits = "123";

        // Act
        var created = FlightNumber.TryCreate(null, digits, out var flightNumber);

        // Assert
        Assert.False(created);
        Assert.Null(flightNumber);
    }
}
