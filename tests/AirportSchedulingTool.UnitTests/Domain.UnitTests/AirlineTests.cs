using AirportSchedulingTool.Domain.Entities;
using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests;

public class AirlineTests
{
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_BlankName_ThrowsArgumentException(string name)
    {
        // Arrange
        Assert.True(IataAirlineCode.TryCreate("RO", out var code));

        // Act & Assert
        Assert.Throws<ArgumentException>(() => new Airline(code!, name));
    }
}
