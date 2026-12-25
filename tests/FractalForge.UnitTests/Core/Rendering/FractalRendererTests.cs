using FractalForge.Core.Coloring;
using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Rendering;
using Xunit;

namespace FractalForge.UnitTests.Core.Rendering;

public sealed class FractalRendererTests
{
    private readonly PaletteRegistry _paletteRegistry = CreateRegistry();

    private FractalRenderer CreateRenderer() => new(_paletteRegistry);

    [Fact]
    public void Render_ValidResult_ReturnsCorrectDimensions()
    {
        // Arrange
        var accumulator = new PixelAccumulator(100, 50);
        accumulator.TryAdd(10, 10, 0.5);

        var result = new GenerationResult(accumulator, 1000);

        // Act
        var frame = CreateRenderer().Render(
            result,
            PaletteKind.Warm, 
            CancellationToken.None);

        // Assert
        Assert.Equal(100, frame.Width);
        Assert.Equal(50, frame.Height);
        Assert.Equal(400, frame.Stride);
        Assert.Equal(100 * 50 * 4, frame.RgbaPixels.Length);
    }

    [Fact]
    public void Render_EmptyAccumulator_ReturnsOpaqueBlackImage()
    {
        // Arrange
        var accumulator = new PixelAccumulator(2, 2);
        var result = new GenerationResult(accumulator, 100);

        // Act
        var frame = CreateRenderer().Render(
            result,
            PaletteKind.Warm, 
            CancellationToken.None);

        // Assert
        var pixels = frame.RgbaPixels.Span;

        for (var i = 0; i < pixels.Length; i += 4)
        {
            Assert.Equal(0, pixels[i]);
            Assert.Equal(0, pixels[i + 1]);
            Assert.Equal(0, pixels[i + 2]);
            Assert.Equal(255, pixels[i + 3]);
        }
    }

    [Fact]
    public void Render_SingleHit_UsesSelectedPaletteColor()
    {
        // Arrange
        var accumulator = new PixelAccumulator(1, 1);
        accumulator.TryAdd(0, 0, 0.5);

        var result = new GenerationResult(accumulator, 1);

        var expectedColor = _paletteRegistry
            .Get(PaletteKind.Warm)
            .Sample(0.5);

        // Act
        var frame = CreateRenderer().Render(
            result,
            PaletteKind.Warm,
            CancellationToken.None);

        // Assert
        var pixels = frame.RgbaPixels.Span;

        Assert.Equal(expectedColor.R, pixels[0]);
        Assert.Equal(expectedColor.G, pixels[1]);
        Assert.Equal(expectedColor.B, pixels[2]);
        Assert.Equal(255, pixels[3]);
    }

    [Fact]
    public void Render_HigherDensity_ProducesBrighterPixel()
    {
        // Arrange
        var accumulator = new PixelAccumulator(2, 1);

        accumulator.TryAdd(0, 0, 0.5);

        for (var i = 0; i < 4; i++)
        {
            accumulator.TryAdd(1, 0, 0.5);
        }

        var result = new GenerationResult(accumulator, 5);

        var baseColor = _paletteRegistry
            .Get(PaletteKind.Warm)
            .Sample(0.5);

        var expectedBrightness = Math.Log(2.0) / Math.Log(5.0);

        var expectedRed = (byte)Math.Round(
            baseColor.R * expectedBrightness,
            MidpointRounding.AwayFromZero);

        // Act
        var frame = CreateRenderer().Render(
            result,
            PaletteKind.Warm,
            CancellationToken.None);

        // Assert
        var pixels = frame.RgbaPixels.Span;

        Assert.Equal(expectedRed, pixels[0]);
        Assert.Equal(baseColor.R, pixels[4]);

        Assert.True(pixels[4] > pixels[0]);
    }

    [Fact]
    public void Render_DifferentPalettes_ProducesDifferentColors()
    {
        // Arrange
        var accumulator = new PixelAccumulator(1, 1);
        accumulator.TryAdd(0, 0, 0.5);

        var result = new GenerationResult(accumulator, 1);
        var renderer = CreateRenderer();

        // Act
        var warm = renderer.Render(result, PaletteKind.Warm, CancellationToken.None);
        var cold = renderer.Render(result, PaletteKind.Cold, CancellationToken.None);

        // Assert
        Assert.False(warm.RgbaPixels.Span.SequenceEqual(
            cold.RgbaPixels.Span));
    }

    [Fact]
    public void Render_UnknownPalette_ThrowsException()
    {
        // Arrange
        var accumulator = new PixelAccumulator(1, 1);
        var result = new GenerationResult(accumulator, 1);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRenderer().Render(
                result,
                (PaletteKind)999,
                CancellationToken.None));
    }

    [Fact]
    public void Render_PreCancelledToken_ThrowsOperationCanceledException()
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);
        var result = new GenerationResult(accumulator, 100);

        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        // Act & Assert
        Assert.Throws<OperationCanceledException>(
            () => CreateRenderer().Render(
                result,
                PaletteKind.Warm,
                cancellationTokenSource.Token));
    }

    [Fact]
    public void Render_PreservesPixelOrder()
    {
        // Arrange
        var accumulator = new PixelAccumulator(2, 2);

        accumulator.TryAdd(0, 0, 0.2);
        accumulator.TryAdd(1, 0, 0.4);
        accumulator.TryAdd(0, 1, 0.6);
        accumulator.TryAdd(1, 1, 0.8);

        var result = new GenerationResult(accumulator, 4);

        // Act
        var frame = CreateRenderer().Render(
            result,
            PaletteKind.Warm,
            CancellationToken.None);

        // Assert
        var pixels = frame.RgbaPixels.Span;

        var first = pixels.Slice(0, 4);
        var second = pixels.Slice(4, 4);
        var third = pixels.Slice(8, 4);
        var fourth = pixels.Slice(12, 4);

        Assert.NotEqual([.. first], [.. second]);
        Assert.NotEqual([.. first], [.. third]);
        Assert.NotEqual([.. second], [.. fourth]);
    }
    
    private static PaletteRegistry CreateRegistry()
    {
        return new PaletteRegistry(
        [
            new GradientPalette(
                PaletteKind.Warm,
                new RgbColor(0, 0, 0),
                new RgbColor(255, 255, 255)),

            new GradientPalette(
                PaletteKind.Cold,
                new RgbColor(0, 0, 0),
                new RgbColor(0, 0, 255)),

            new GradientPalette(
                PaletteKind.Neon,
                new RgbColor(0, 0, 0),
                new RgbColor(255, 0, 255)),

            new GradientPalette(
                PaletteKind.Pastel,
                new RgbColor(255, 255, 255),
                new RgbColor(255, 200, 200)),

            new GradientPalette(
                PaletteKind.Mono,
                new RgbColor(0, 0, 0),
                new RgbColor(255, 255, 255))
        ]);
    }
}
