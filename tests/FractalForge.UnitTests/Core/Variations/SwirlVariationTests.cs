using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Variations;

public sealed class SwirlVariationTests
{
    private const double Precision = 1e-12;

    private readonly SwirlVariation _variation = new();

    [Fact]
    public void TryApply_KnownPoint_ReturnsExpectedResult()
    {
        // Arrange
        var point = new Point2D(1.0, 0.0);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.InRange( Math.Abs(result.X - Math.Sin(1.0)), 0.0, Precision);
        Assert.InRange( Math.Abs(result.Y - Math.Cos(1.0)), 0.0, Precision);
    }

    [Fact]
    public void TryApply_Origin_ReturnsOrigin()
    {
        // Arrange
        var point = new Point2D(0.0, 0.0);

        // Act
        var success = _variation.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.Equal(new Point2D(0.0, 0.0), result);
    }

    [Fact]
    public void Kind_ReturnsSwirl()
        => Assert.Equal(VariationKind.Swirl, _variation.Kind);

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