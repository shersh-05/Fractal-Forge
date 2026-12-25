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
        var validationErrors = GenerationOptionsValidator.Validate(options);

        if (validationErrors.Count > 0)
            throw new ArgumentException(
                "Invalid generation options:" + Environment.NewLine +
                string.Join(Environment.NewLine, validationErrors),
                nameof(options));

        cancellationToken.ThrowIfCancellationRequested();

        var workerCount = (int)Math.Min(options.Parallelism, options.Iterations);
        var iterationsPerWorker = IterationDistributor.Distribute(options.Iterations, workerCount);
        var selector = new WeightedVariationSelector(options.Variations, variationRegistry);
        var progressLock = new object();
        var firstPassCompleted = 0L;
        var secondPassCompleted = 0L;
        var lastReportedProgress = 0L;

        var progressReportInterval = Math.Max(1L, options.Iterations / 100);

        progress?.Report(new GenerationProgress(0, options.Iterations));

        void ReportWorkerProgress(int pass, long workerCompletedIterations)
        {
            lock (progressLock)
            {
                if (pass == 0)
                    firstPassCompleted += workerCompletedIterations;
                else
                    secondPassCompleted += workerCompletedIterations;

                var completedIterations = Math.Min(options.Iterations, (firstPassCompleted + secondPassCompleted) / 2);

                if (completedIterations <= lastReportedProgress)
                    return;

                lastReportedProgress = completedIterations;

                progress.Report(new GenerationProgress(completedIterations, options.Iterations));
            }
        }

        Action<int, long>? reportWorkerProgress = progress is null
            ? null
            : ReportWorkerProgress;

        var workerBounds = new PointBounds[workerCount];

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
                var bounds = new PointBounds();

                GenerateWorker(
                    workerIndex,
                    iterationsPerWorker[workerIndex],
                    options,
                    selector,
                    viewport: null,
                    bounds,
                    progressPass: 0,
                    progressReportInterval,
                    reportWorkerProgress,
                    cancellationToken);

                workerBounds[workerIndex] = bounds;
            });

        cancellationToken.ThrowIfCancellationRequested();

        var combinedBounds = new PointBounds();

        foreach (var bounds in workerBounds) combinedBounds.MergeFrom(bounds);

        var viewport = combinedBounds.HasPoints
            ? FractalViewport.CreateFromBounds(
                options.Width,
                options.Height,
                combinedBounds.MinX,
                combinedBounds.MaxX,
                combinedBounds.MinY,
                combinedBounds.MaxY)
            : FractalViewport.CreateDefault(options.Width, options.Height);

        var accumulators = new PixelAccumulator[workerCount];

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
                var accumulator = GenerateWorker(
                    workerIndex,
                    iterationsPerWorker[workerIndex],
                    options,
                    selector,
                    viewport,
                    bounds: null,
                    progressPass: 1,
                    progressReportInterval,
                    reportWorkerProgress,
                    cancellationToken);

                accumulators[workerIndex] = accumulator
                    ?? throw new InvalidOperationException("Worker did not produce a pixel accumulator.");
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

    private static PixelAccumulator? GenerateWorker(
        int workerIndex,
        long iterations,
        GenerationOptions options,
        WeightedVariationSelector selector,
        FractalViewport? viewport,
        PointBounds? bounds,
        int progressPass,
        long progressReportInterval,
        Action<int, long>? reportCompletedIterations,
        CancellationToken cancellationToken)
    {
        var random = new SplitMix64RandomSource(
            options.Parallelism == 1
                ? options.Seed
                : SplitMix64RandomSource.DeriveWorkerSeed(
                    options.Seed,
                    workerIndex));

        var accumulator = viewport is null
            ? null
            : new PixelAccumulator(options.Width, options.Height);

        var initialPoint = CreateInitialPoint(random);
        var currentPoint = initialPoint;
        var currentColor = InitialColor;

        var unreportedIterations = 0L;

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
            }
            else
            {
                currentPoint = nextPoint;

                currentColor = (
                    currentColor + GetVariationColor(selectedVariationKind)
                ) / 2.0;

                bounds?.Include(currentPoint);

                if (viewport is not null && viewport.TryMap(currentPoint, out var x, out var y))
                    accumulator!.TryAdd(x, y, currentColor);
            }

            if (reportCompletedIterations is null)
                continue;

            unreportedIterations++;

            if (unreportedIterations < progressReportInterval)
                continue;

            reportCompletedIterations(progressPass, unreportedIterations);

            unreportedIterations = 0;

            cancellationToken.ThrowIfCancellationRequested();
        }

        if (unreportedIterations > 0)
            reportCompletedIterations?.Invoke(progressPass, unreportedIterations);

        return accumulator;
    }

    private static Point2D CreateInitialPoint(IRandomSource random)
        => new(
            random.NextDouble() * InitialCoordinateRange + InitialCoordinateOffset,
            random.NextDouble() * InitialCoordinateRange + InitialCoordinateOffset);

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

    private sealed class PointBounds
    {
        public bool HasPoints { get; private set; }

        public double MinX { get; private set; }
        public double MaxX { get; private set; }

        public double MinY { get; private set; }
        public double MaxY { get; private set; }

        public void Include(Point2D point)
        {
            if (!point.IsFinite)
                return;

            if (!HasPoints)
            {
                MinX = point.X;
                MaxX = point.X;
                MinY = point.Y;
                MaxY = point.Y;

                HasPoints = true;
                return;
            }

            MinX = Math.Min(MinX, point.X);
            MaxX = Math.Max(MaxX, point.X);

            MinY = Math.Min(MinY, point.Y);
            MaxY = Math.Max(MaxY, point.Y);
        }

        public void MergeFrom(PointBounds other)
        {
            if (!other.HasPoints)
                return;

            if (!HasPoints)
            {
                MinX = other.MinX;
                MaxX = other.MaxX;
                MinY = other.MinY;
                MaxY = other.MaxY;

                HasPoints = true;
                return;
            }

            MinX = Math.Min(MinX, other.MinX);
            MaxX = Math.Max(MaxX, other.MaxX);

            MinY = Math.Min(MinY, other.MinY);
            MaxY = Math.Max(MaxY, other.MaxY);
        }
    }
}