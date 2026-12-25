using FractalForge.Core.Coloring;
using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Rendering;
using FractalForge.Infrastructure.Imaging;
using SkiaSharp;
using Xunit;

namespace FractalForge.UnitTests.Infrastructure.Imaging;

public sealed class SkiaPngEncoderTests
{
    private readonly SkiaPngEncoder _encoder = new();

    [Fact]
    public void Encode_ValidFrame_ReturnsPngData()
    {
        // Arrange
        var frame = CreateFrame();

        // Act
        var png = _encoder.Encode(frame);

        // Assert
        Assert.NotEmpty(png);

        byte[] expectedSignature = [ 137, 80, 78, 71, 13, 10, 26, 10 ];

        Assert.True(png.Length >= expectedSignature.Length);
        Assert.Equal(expectedSignature, png[..expectedSignature.Length]);
    }

    [Fact]
    public void Encode_ValidFrame_PreservesImageDimensions()
    {
        // Arrange
        var frame = CreateFrame();

        // Act
        var png = _encoder.Encode(frame);

        using var decoded = SKBitmap.Decode(png)
            ?? throw new InvalidOperationException("Failed to decode the generated PNG.");

        // Assert
        Assert.Equal(frame.Width, decoded.Width);
        Assert.Equal(frame.Height, decoded.Height);
    }

    [Fact]
    public void Encode_ValidFrame_PreservesRgbaPixels()
    {
        // Arrange
        var frame = CreateFrame();

        // Act
        var png = _encoder.Encode(frame);

        using var decoded = SKBitmap.Decode(png)
            ?? throw new InvalidOperationException("Failed to decode the generated PNG.");

        var expectedPixels = frame.RgbaPixels.Span;

        // Assert
        for (var y = 0; y < frame.Height; y++)
        {
            for (var x = 0; x < frame.Width; x++)
            {
                var pixel = decoded.GetPixel(x, y);

                var offset = y * frame.Stride + x * 4;

                Assert.Equal(expectedPixels[offset], pixel.Red);
                Assert.Equal(expectedPixels[offset + 1], pixel.Green);
                Assert.Equal(expectedPixels[offset + 2], pixel.Blue);
                Assert.Equal(expectedPixels[offset + 3], pixel.Alpha);
            }
        }
    }
    
    private static FractalFrame CreateFrame()
    {
        var accumulator = new PixelAccumulator(2, 2);

        accumulator.TryAdd(0, 0, 0.1);
        accumulator.TryAdd(1, 0, 0.3);
        accumulator.TryAdd(0, 1, 0.6);
        accumulator.TryAdd(1, 1, 0.9);

        var result = new GenerationResult(accumulator, 4);

        var paletteRegistry = new PaletteRegistry(
        [
            new GradientPalette(
                PaletteKind.Warm,
                new RgbColor(10, 20, 30),
                new RgbColor(240, 180, 120))
        ]);

        var renderer = new FractalRenderer(paletteRegistry);

        return renderer.Render(result, PaletteKind.Warm, CancellationToken.None);
    }
}
