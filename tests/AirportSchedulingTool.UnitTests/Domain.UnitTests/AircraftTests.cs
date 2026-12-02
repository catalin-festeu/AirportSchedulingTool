using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests;

public class AircraftTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveCapacity_ThrowsArgumentOutOfRangeException(int capacity)
    {
        // Arrange
        Assert.True(IataAircraftCode.TryCreate("738", out var code));
        Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));
        var airlineId = Guid.NewGuid();

        // Act
        Action act = () => new Aircraft("Boeing 737-800", code!, airlineId, tailNumber!, capacity);

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    [Fact]
    public void Constructor_ValidTailNumber_RetainsRegistration()
    {
        // Arrange
        Assert.True(IataAircraftCode.TryCreate("738", out var code));
        Assert.True(TailNumber.TryCreate("YR-ABC", out var tailNumber));

        // Act
        var aircraft = new Aircraft("Boeing 737-800", code!, Guid.NewGuid(), tailNumber!, 189);

        // Assert
        Assert.Equal(tailNumber, aircraft.TailNumber);
    }
}
