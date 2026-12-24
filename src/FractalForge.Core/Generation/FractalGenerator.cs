
using FractalForge.Core.Configuration;
using FractalForge.Core.Geometry;
using FractalForge.Core.Random;
using FractalForge.Core.Rendering;
using FractalForge.Core.Validation;
using FractalForge.Core.Variations;

namespace FractalForge.Core.Generation;

public sealed class FractalGenerator(IVariationRegistry variationRegistry) : IFractalGenerator
{
    private const double InitialCoordinateRange = 2.0;
    private const double InitialCoordinateOffset = -1.0;
    private const double InitialColor = 0.5;

    private const long CancellationCheckInterval = 1024;

    public GenerationResult Generate(
        GenerationOptions options,
        IProgress<GenerationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var validationErrors = GenerationOptionsValidator.Validate(options);

        if (validationErrors.Count > 0)
            throw new ArgumentException(
                "Invalid generation options:" + Environment.NewLine +
                string.Join(Environment.NewLine, validationErrors), nameof(options));

        if (options.Parallelism != 1)
            throw new NotSupportedException(
                "Parallel generation is not implemented yet. Set Parallelism to 1.");

        cancellationToken.ThrowIfCancellationRequested();

        var selector = new WeightedVariationSelector(options.Variations, variationRegistry);
        var random = new SplitMix64RandomSource(options.Seed);
        
        var initialPoint = CreateInitialPoint(random);
        
        var currentPoint = initialPoint;
        var currentColor = InitialColor;
        
        var viewport = FractalViewport.CreateDefault(options.Width, options.Height);
        var accumulator = new PixelAccumulator(options.Width, options.Height);
        var progressInterval = Math.Max(1L, options.Iterations / 100);

        progress?.Report(new GenerationProgress(0, options.Iterations));

        for (long iteration = 0; iteration < options.Iterations; iteration++)
        {
            if (iteration % CancellationCheckInterval == 0)
                cancellationToken.ThrowIfCancellationRequested();

            if (!TryGenerateNextPoint(currentPoint, options.AffineTransform, selector, random, out var nextPoint,
                    out var selectedVariationKind))
            {
                currentPoint = initialPoint;
                currentColor = InitialColor;
            }
            else
            {
                currentPoint = nextPoint;

                var variationColor = GetVariationColor(selectedVariationKind);

                currentColor = (currentColor + variationColor) / 2.0;

                if (viewport.TryMap(currentPoint, out var pixelX, out var pixelY))
                    accumulator.TryAdd(pixelX, pixelY, currentColor);
            }

            var completedIterations = iteration + 1;

            if (completedIterations % progressInterval == 0 || completedIterations == options.Iterations)
                progress?.Report(new GenerationProgress(
                    completedIterations,
                    options.Iterations));
        }

        cancellationToken.ThrowIfCancellationRequested();

        return new GenerationResult(accumulator, options.Iterations);
    }

    private static Point2D CreateInitialPoint(IRandomSource random)
    {
        var x = random.NextDouble() * InitialCoordinateRange + InitialCoordinateOffset;
        var y = random.NextDouble() * InitialCoordinateRange + InitialCoordinateOffset;

        return new Point2D(x, y);
    }


    private static bool TryGenerateNextPoint(
        Point2D currentPoint,
        AffineTransform affineTransform,
        WeightedVariationSelector selector,
        IRandomSource random,
        out Point2D nextPoint,
        out VariationKind selectedVariationKind)
    {
        nextPoint = default;
        selectedVariationKind = default;

        if (!affineTransform.TryApply(currentPoint, out var affinePoint))
            return false;

        var selectedVariation = selector.Select(random);

        selectedVariationKind = selectedVariation.Kind;

        return selectedVariation.TryApply(affinePoint, out nextPoint);
    }


    private static double GetVariationColor(VariationKind kind)
        => (int)kind / (double)(Enum.GetValues<VariationKind>().Length - 1);
}
