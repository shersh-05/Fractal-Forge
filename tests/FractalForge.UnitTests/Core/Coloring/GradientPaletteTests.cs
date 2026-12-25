using FractalForge.Core.Coloring;
using FractalForge.Core.Configuration;
using Xunit;

namespace FractalForge.UnitTests.Core.Coloring;

public sealed class GradientPaletteTests
{
    private readonly RgbColor _first = new(0, 0, 0);
    private readonly RgbColor _second = new(100, 150, 200);

    [Fact]
    public void Sample_Zero_ReturnsFirstStop()
    {
        var palette = new GradientPalette(
            PaletteKind.Warm,
            _first,
            _second);

        var result = palette.Sample(0.0);

        Assert.Equal(_first, result);
    }

    [Fact]
    public void Sample_One_ReturnsLastStop()
    {
        var palette = new GradientPalette(
            PaletteKind.Warm,
            _first,
            _second);

        var result = palette.Sample(1.0);

        Assert.Equal(_second, result);
    }

    [Fact]
    public void Sample_Middle_ReturnsInterpolatedColor()
    {
        var palette = new GradientPalette(
            PaletteKind.Warm,
            _first,
            _second);

        var result = palette.Sample(0.5);

        Assert.Equal(new RgbColor(50, 75, 100), result);
    }

    [Fact]
    public void Sample_MultipleStops_UsesCorrectSegment()
    {
        var palette = new GradientPalette(
            PaletteKind.Warm,
            new RgbColor(0, 0, 0),
            new RgbColor(100, 100, 100),
            new RgbColor(200, 200, 200));

        var result = palette.Sample(0.25);

        Assert.Equal(new RgbColor(50, 50, 50), result);
    }

    [Fact]
    public void Sample_InvalidCoordinate_ThrowsException()
    {
        var palette = new GradientPalette(
            PaletteKind.Warm,
            _first,
            _second);

        Assert.Throws<ArgumentOutOfRangeException>(() => palette.Sample(-0.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => palette.Sample(1.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => palette.Sample(double.NaN));
    }

    [Fact]
    public void Constructor_LessThanTwoStops_ThrowsException()
        => Assert.Throws<ArgumentException>(
            () => new GradientPalette(
                PaletteKind.Warm,
                _first));
}
