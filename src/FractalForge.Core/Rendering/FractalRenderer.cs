
using FractalForge.Core.Coloring;
using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
namespace FractalForge.Core.Rendering;

public sealed class FractalRenderer(IPaletteRegistry paletteRegistry)
{
    private const int CancellationCheckInterval = 4096;

    public FractalFrame Render(GenerationResult result, PaletteKind paletteKind, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);

        cancellationToken.ThrowIfCancellationRequested();

        var palette = paletteRegistry.Get(paletteKind);

        var accumulator = result.Accumulator;

        var width = accumulator.Width;
        var height = accumulator.Height;

        var hitCounts = accumulator.HitCounts.Span;
        var colorSums = accumulator.ColorSums.Span;

        var pixelCount = (long)width * height;

        if (pixelCount > Array.MaxLength / 4)
            throw new ArgumentOutOfRangeException(nameof(result), "Image is too large to create an RGBA buffer.");

        var rgbaPixels = new byte[(int)(pixelCount * 4)];

        long maxHitCount = 0;

        for (var i = 0; i < hitCounts.Length; i++)
        {
            if (i % CancellationCheckInterval == 0)
                cancellationToken.ThrowIfCancellationRequested();

            if (hitCounts[i] > maxHitCount)
                maxHitCount = hitCounts[i];
        }

        var logMaxDensity = maxHitCount > 0
            ? Math.Log(1.0 + maxHitCount)
            : 1.0;

        for (var i = 0; i < hitCounts.Length; i++)
        {
            if (i % CancellationCheckInterval == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var pixelOffset = i * 4;
            var hitCount = hitCounts[i];

            rgbaPixels[pixelOffset + 3] = 255;

            if (hitCount == 0) continue;

            var density = Math.Log(1.0 + hitCount) / logMaxDensity;

            density = Math.Clamp(density, 0.0, 1.0);

            var colorCoordinate = colorSums[i] / hitCount;

            if (!double.IsFinite(colorCoordinate))
                throw new InvalidOperationException("Pixel contains an invalid accumulated color coordinate.");

            colorCoordinate = Math.Clamp(colorCoordinate, 0.0, 1.0);

            var color = palette.Sample(colorCoordinate);

            rgbaPixels[pixelOffset] = ScaleChannel(color.R, density);
            rgbaPixels[pixelOffset + 1] = ScaleChannel(color.G, density);
            rgbaPixels[pixelOffset + 2] = ScaleChannel(color.B, density);
        }

        cancellationToken.ThrowIfCancellationRequested();

        return new FractalFrame(width, height, rgbaPixels);
    }

    private static byte ScaleChannel(byte channel, double brightness)
        => (byte)Math.Clamp(
            (int)Math.Round(channel * brightness, MidpointRounding.AwayFromZero),
            0,
            255);
}
