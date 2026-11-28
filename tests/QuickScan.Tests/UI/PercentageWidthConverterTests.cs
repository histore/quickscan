using System.Globalization;
using QuickScan.UI.Converters;
using Xunit;

namespace QuickScan.Tests.UI;

public sealed class PercentageWidthConverterTests
{
    private readonly PercentageWidthConverter _converter = new();

    [Theory]
    [InlineData(200.0, 50.0, 100.0)]
    [InlineData(200.0, 100.0, 200.0)]
    [InlineData(200.0, 150.0, 200.0)] // Clamped to 100%
    [InlineData(200.0, 0.0, 2.0)]     // Minimum visible bar width of 2px
    [InlineData(200.0, -10.0, 2.0)]   // Negative clamped to 0% -> 2px minimum
    public void Convert_WithValidInputs_ReturnsExpectedWidth(double totalWidth, double percentage, double expected)
    {
        // Act
        var result = _converter.Convert(new object?[] { totalWidth, percentage }, typeof(double), null, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(double.NaN, 50.0)]
    [InlineData(double.PositiveInfinity, 50.0)]
    [InlineData(200.0, double.NaN)]
    [InlineData(200.0, double.NegativeInfinity)]
    [InlineData(0.0, 50.0)]
    [InlineData(-100.0, 50.0)]
    public void Convert_WithInvalidNumbers_ReturnsZero(double totalWidth, double percentage)
    {
        // Act
        var result = _converter.Convert(new object?[] { totalWidth, percentage }, typeof(double), null, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(0.0, result);
    }

    [Fact]
    public void Convert_WithInsufficientOrWrongTypeValues_ReturnsZero()
    {
        Assert.Equal(0.0, _converter.Convert(new object?[] { 100.0 }, typeof(double), null, CultureInfo.InvariantCulture));
        Assert.Equal(0.0, _converter.Convert(new object?[] { "invalid", 50.0 }, typeof(double), null, CultureInfo.InvariantCulture));
    }
}
