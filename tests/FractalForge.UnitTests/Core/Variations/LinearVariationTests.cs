using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Variations;

public sealed class LinearVariationTests
{
    private readonly LinearVariation _variation = new();

    [Fact]
    public void TryApply_ValidPoint_ReturnsSamePoint()
    {
        // Arrange
        var point = new Point2D(3.5, -2.7);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.Equal(point, result);
    }

    [Fact]
    public void Kind_ReturnsLinear() => Assert.Equal(VariationKind.Linear, _variation.Kind);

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