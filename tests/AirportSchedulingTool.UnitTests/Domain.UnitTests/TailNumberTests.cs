using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests;

public class TailNumberTests
{
    [Theory]
    [InlineData(" yr-abc ", "YR-ABC")]
    [InlineData("N123AB", "N123AB")]
    public void TryCreate_AcceptedRegistration_ReturnsNormalizedTailNumber(string input, string expected)
    {
        // Arrange & Act
        var created = TailNumber.TryCreate(input, out var tailNumber);

        // Assert
        Assert.True(created);
        Assert.Equal(expected, tailNumber!.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("YR-")]
    [InlineData("YR--ABC")]
    public void TryCreate_InvalidRegistration_ReturnsFalse(string? input)
    {
        // Arrange & Act
        var created = TailNumber.TryCreate(input, out var tailNumber);

        // Assert
        Assert.False(created);
        Assert.Null(tailNumber);
    }
}
