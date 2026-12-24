using FractalForge.Core.Rendering;

namespace FractalForge.Core.Generation;

public class GenerationResult
{
    public PixelAccumulator Accumulator { get; }

    public long Iterations { get; }

    public long PlottedPoints => Accumulator.TotalHits;
    public int Width => Accumulator.Width;
    public int Height => Accumulator.Height;

    public GenerationResult(PixelAccumulator accumulator, long iterations)
    {
        ArgumentNullException.ThrowIfNull(accumulator);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(iterations);

        Accumulator = accumulator;
        Iterations = iterations;
    }
}