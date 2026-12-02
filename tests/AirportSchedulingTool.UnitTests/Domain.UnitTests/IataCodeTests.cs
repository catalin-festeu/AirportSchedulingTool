using AirportSchedulingTool.Domain.ValueObjects;

namespace AirportSchedulingTool.UnitTests.Domain.UnitTests;

public class IataCodeTests
{
    [Theory]
    [InlineData(" RO ", "RO")]
    [InlineData("W6", "W6")]
    [InlineData("9U", "9U")]
    public void AirlineCode_AcceptedFormat_ReturnsTrimmedCode(string input, string expected)
    {
        // Arrange & Act
        var created = IataAirlineCode.TryCreate(input, out var code);

        // Assert
        Assert.True(created);
        Assert.Equal(expected, code!.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("R")]
    [InlineData("ROT")]
    [InlineData("12")]
    [InlineData("ro")]
    public void AirlineCode_InvalidFormat_ReturnsFalse(string input)
    {
        // Arrange & Act
        var created = IataAirlineCode.TryCreate(input, out var code);

        // Assert
        Assert.False(created);
        Assert.Null(code);
    }

    [Fact]
    public void AirportCode_PaddedValidCode_ReturnsTrimmedCode()
    {
        // Arrange
        const string input = " OTP ";

        // Act
        var created = IataAirportCode.TryCreate(input, out var code);

        // Assert
        Assert.True(created);
        Assert.Equal("OTP", code!.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("OT")]
    [InlineData("OTPQ")]
    [InlineData("OT1")]
    [InlineData("otp")]
    public void AirportCode_InvalidFormat_ReturnsFalse(string? input)
    {
        // Arrange & Act
        var created = IataAirportCode.TryCreate(input, out var code);

        // Assert
        Assert.False(created);
        Assert.Null(code);
    }

    [Theory]
    [InlineData(" 738 ", "738")]
    [InlineData("32N", "32N")]
    public void AircraftCode_AcceptedFormat_ReturnsTrimmedCode(string input, string expected)
    {
        // Arrange & Act
        var created = IataAircraftCode.TryCreate(input, out var code);

        // Assert
        Assert.True(created);
        Assert.Equal(expected, code!.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("73")]
    [InlineData("738X")]
    [InlineData("7-8")]
    [InlineData("32n")]
    public void AircraftCode_InvalidFormat_ReturnsFalse(string? input)
    {
        // Arrange & Act
        var created = IataAircraftCode.TryCreate(input, out var code);

        // Assert
        Assert.False(created);
        Assert.Null(code);
    }
}
