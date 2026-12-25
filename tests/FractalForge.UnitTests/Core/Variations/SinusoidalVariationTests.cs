using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Variations;

public sealed class SinusoidalVariationTests
{
    private const double Precision = 1e-12;

    private readonly SinusoidalVariation _variation = new();

    [Fact]
    public void TryApply_ZeroPoint_ReturnsZeroPoint()
    {
        // Arrange
        var point = new Point2D(0.0, 0.0);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.Equal(0.0, result.X);
        Assert.Equal(0.0, result.Y);
    }

    [Fact]
    public void TryApply_KnownPoint_ReturnsExpectedResult()
    {
        // Arrange
        var point = new Point2D(
            Math.PI / 2.0,
            -Math.PI / 2.0);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.InRange( Math.Abs(result.X - 1.0), 0.0, Precision);
        Assert.InRange( Math.Abs(result.Y + 1.0), 0.0, Precision);
    }

    [Fact]
    public void TryApply_ArbitraryPoint_ReturnsSineOfCoordinates()
    {
        // Arrange
        var point = new Point2D(0.75, -1.25);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.Equal(Math.Sin(point.X), result.X);
        Assert.Equal(Math.Sin(point.Y), result.Y);
    }

    [Fact]
    public void Kind_ReturnsSinusoidal() => Assert.Equal(VariationKind.Sinusoidal, _variation.Kind);

    [Theory]
    [InlineData(double.NaN, 1.0)]
    [InlineData(1.0, double.NaN)]
    [InlineData(double.PositiveInfinity, 0.0)]
    [InlineData(0.0, double.NegativeInfinity)]
    public void TryApply_NonFinitePoint_ReturnsFalse(double x, double y)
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