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
            "Invalid generation options:" + Environment.NewLine + string.Join(Environment.NewLine, validationErrors),
            nameof(options));

    cancellationToken.ThrowIfCancellationRequested();

    var workerCount = (int)Math.Min(options.Parallelism, options.Iterations);
    var iterationsPerWorker = IterationDistributor.Distribute(options.Iterations, workerCount);
    var selector = new WeightedVariationSelector(options.Variations, variationRegistry);
    var viewport = FractalViewport.CreateDefault(options.Width, options.Height);
    var accumulators = new PixelAccumulator[workerCount];
    var progressLock = new object();
    var completedIterations = 0L;

    progress?.Report(new GenerationProgress(0, options.Iterations));

    Parallel.For(
        0,
        workerCount,
        new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = options.Parallelism
        },
        workerIndex =>
        {
            var workerIterations = iterationsPerWorker[workerIndex];

            var accumulator = GenerateWorker(
                workerIndex,
                workerIterations,
                options,
                selector,
                viewport,
                cancellationToken);

            accumulators[workerIndex] = accumulator;

            if (workerIterations <= 0) return;
            
            lock (progressLock)
            {
                completedIterations += workerIterations;
                progress?.Report(new GenerationProgress(completedIterations, options.Iterations));
            }
        });

    cancellationToken.ThrowIfCancellationRequested();

    var resultAccumulator = new PixelAccumulator(options.Width, options.Height);

    foreach (var accumulator in accumulators)
    {
        cancellationToken.ThrowIfCancellationRequested();
        resultAccumulator.MergeFrom(accumulator);
    }

    return new GenerationResult(resultAccumulator, options.Iterations);
}
    
    private static PixelAccumulator GenerateWorker(
        int workerIndex,
        long iterations,
        GenerationOptions options,
        WeightedVariationSelector selector,
        FractalViewport viewport,
        CancellationToken cancellationToken)
    {
        var random = new SplitMix64RandomSource(
            options.Parallelism == 1
                ? options.Seed
                : SplitMix64RandomSource.DeriveWorkerSeed(
                    options.Seed,
                    workerIndex));

        var accumulator = new PixelAccumulator(options.Width, options.Height);
        var initialPoint = CreateInitialPoint(random);
        var currentPoint = initialPoint;
        var currentColor = InitialColor;

        for (long iteration = 0; iteration < iterations; iteration++)
        {
            if (iteration % CancellationCheckInterval == 0)
                cancellationToken.ThrowIfCancellationRequested();

            if (!TryGenerateNextPoint(
                    currentPoint,
                    options.AffineTransform,
                    selector,
                    random,
                    out var nextPoint,
                    out var selectedVariationKind))
            {
                currentPoint = initialPoint;
                currentColor = InitialColor;
                continue;
            }

            currentPoint = nextPoint;

            currentColor = (currentColor + GetVariationColor(selectedVariationKind)) / 2.0;

            if (viewport.TryMap(currentPoint, out var x, out var y))
                accumulator.TryAdd(x, y, currentColor);
        }

        return accumulator;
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
