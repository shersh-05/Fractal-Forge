using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Variations;

public sealed class HorseshoeVariationTests
{
    private const double Precision = 1e-12;

    private readonly HorseshoeVariation _variation = new();

    [Fact]
    public void TryApply_KnownPoint_ReturnsExpectedResult()
    {
        // Arrange
        var point = new Point2D(1.0, 2.0);
        var radius = Math.Sqrt(5.0);
        var expectedX = -3.0 / radius;
        var expectedY = 4.0 / radius;

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.InRange( Math.Abs(result.X - expectedX), 0.0, Precision);
        Assert.InRange( Math.Abs(result.Y - expectedY), 0.0, Precision);
    }

    [Fact]
    public void TryApply_Origin_ReturnsFalse()
    {
        // Arrange
        var point = new Point2D(0.0, 0.0);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.False(success);
        Assert.Equal(default, result);
    }

    [Fact]
    public void Kind_ReturnsHorseshoe()
        => Assert.Equal(VariationKind.Horseshoe, _variation.Kind);

    [Theory]
    [InlineData(double.NaN, 1.0)]
    [InlineData(1.0, double.NaN)]
    [InlineData(double.PositiveInfinity, 0.0)]
    [InlineData(0.0, double.NegativeInfinity)]
    [InlineData(double.MaxValue, 0.0)]
    public void TryApply_InvalidPoint_ReturnsFalse(double x, double y)
    {
        // Arrange
        var point = new Point2D(x, y);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.False(success);
        Assert.Equal(default, result);
    }
}