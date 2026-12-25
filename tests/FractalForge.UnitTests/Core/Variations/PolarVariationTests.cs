using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Variations;

public sealed class PolarVariationTests
{
    private const double Precision = 1e-12;

    private readonly PolarVariation _variation = new();

    [Fact]
    public void TryApply_KnownPoint_ReturnsExpectedResult()
    {
        var point = new Point2D(0.0, 1.0);

        var success = _variation.TryApply(point, out var result);

        Assert.True(success);
        Assert.InRange(Math.Abs(result.X - 0.5), 0.0, Precision);
        Assert.InRange(Math.Abs(result.Y), 0.0, Precision);
    }

    [Fact]
    public void TryApply_NegativeXAxis_ReturnsExpectedResult()
    {
        var point = new Point2D(-1.0, 0.0);

        var success = _variation.TryApply(point, out var result);

        Assert.True(success);
        Assert.InRange(Math.Abs(result.X - 1.0), 0.0, Precision);
        Assert.InRange(Math.Abs(result.Y), 0.0, Precision);
    }

    [Fact]
    public void TryApply_Origin_ReturnsExpectedResult()
    {
        var point = new Point2D(0.0, 0.0);

        var success = _variation.TryApply(point, out var result);

        Assert.True(success);
        Assert.Equal(new Point2D(0.0, -1.0), result);
    }

    [Fact]
    public void Kind_ReturnsPolar()
        => Assert.Equal(VariationKind.Polar, _variation.Kind);

    [Theory]
    [InlineData(double.NaN, 1.0)]
    [InlineData(1.0, double.NaN)]
    [InlineData(double.PositiveInfinity, 0.0)]
    [InlineData(0.0, double.NegativeInfinity)]
    [InlineData(double.MaxValue, double.MaxValue)]
    public void TryApply_InvalidPoint_ReturnsFalse(double x, double y)
    {
        var point = new Point2D(x, y);

        var success = _variation.TryApply(point, out var result);

        Assert.False(success);
        Assert.Equal(default, result);
    }
}