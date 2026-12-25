using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Generation;

public sealed class FractalGeneratorTests
{
    private readonly IVariationRegistry _registry = CreateRegistry();

    [Fact]
    public void Generate_ValidOptions_ReturnsExpectedResult()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);
        var options = CreateOptions();

        // Act
        var result = generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(options.Width, result.Width);
        Assert.Equal(options.Height, result.Height);
        Assert.Equal(options.Iterations, result.Iterations);

        Assert.True(result.PlottedPoints > 0);
        Assert.True(result.PlottedPoints <= result.Iterations);
    }

    [Fact]
    public void Generate_SameSeed_ProducesIdenticalResults()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);
        var options = CreateOptions(seed: 5);

        // Act
        var first = generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);
        var second = generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.True(first.Accumulator.HitCounts.Span.SequenceEqual(
            second.Accumulator.HitCounts.Span));

        Assert.True(first.Accumulator.ColorSums.Span.SequenceEqual(
            second.Accumulator.ColorSums.Span));
    }

    [Fact]
    public void Generate_DifferentSeeds_ProduceDifferentResults()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);

        var firstOptions = CreateOptions(seed: 5);
        var secondOptions = CreateOptions(seed: 6);

        // Act
        var first = generator.Generate(firstOptions, cancellationToken: TestContext.Current.CancellationToken);
        var second = generator.Generate(secondOptions, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        var sameHitCounts = first.Accumulator.HitCounts.Span.SequenceEqual(
            second.Accumulator.HitCounts.Span);

        var sameColors = first.Accumulator.ColorSums.Span.SequenceEqual(
            second.Accumulator.ColorSums.Span);

        Assert.False(sameHitCounts && sameColors);
    }

    [Fact]
    public void Generate_ReportsProgress()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);
        var options = CreateOptions(iterations: 1000);

        var reports = new List<GenerationProgress>();
        var progress = new InlineProgress<GenerationProgress>(reports.Add);

        // Act
        generator.Generate(options, progress, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotEmpty(reports);

        Assert.Equal(0, reports[0].CompletedIterations);
        Assert.Equal(options.Iterations, reports[^1].CompletedIterations);

        Assert.Contains(reports, report =>
            report.CompletedIterations > 0 &&
            report.CompletedIterations < options.Iterations);

        for (var i = 1; i < reports.Count; i++)
            Assert.True(reports[i].CompletedIterations > reports[i - 1].CompletedIterations);

        Assert.All(reports, report =>
        {
            Assert.InRange(report.CompletedIterations, 0, options.Iterations);
            Assert.Equal(options.Iterations, report.TotalIterations);
        });

        Assert.Equal(100.0, reports[^1].Percentage);
        Assert.True(reports[^1].IsCompleted);
    }

    [Fact]
    public void Generate_PreCancelledToken_ThrowsOperationCanceledException()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);
        var options = CreateOptions();

        using var cancellationTokenSource = new CancellationTokenSource();

        cancellationTokenSource.Cancel();

        // Act & Assert
        Assert.Throws<OperationCanceledException>(
            () => generator.Generate(
                options,
                cancellationToken: cancellationTokenSource.Token));
    }


    [Fact]
    public void Generate_ProgressCallbackCancelsGeneration_ThrowsOperationCanceledException()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);
        var options = CreateOptions(iterations: 50_000);

        using var cancellationTokenSource = new CancellationTokenSource();

        var progress = new CancellingProgress(cancellationTokenSource);

        // Act & Assert
        Assert.Throws<OperationCanceledException>(
            () => generator.Generate(options, progress, cancellationTokenSource.Token));
    }


    [Fact]
    public void Generate_InvalidOptions_ThrowsArgumentException()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);

        var options = CreateOptions() with { Width = 0 };

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Generate_ParallelismGreaterThanOne_CompletesSuccessfully()
    {
        // Arrange
        var options = CreateOptions() with
        {
            Width = 128,
            Height = 128,
            Iterations = 10_000,
            Parallelism = 4
        };

        var generator = new FractalGenerator(CreateRegistry());

        // Act
        var result = generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(options.Iterations, result.Iterations);
        Assert.Equal(options.Width, result.Accumulator.Width);
        Assert.Equal(options.Height, result.Accumulator.Height);
        Assert.True(result.Accumulator.TotalHits > 0);
    }

    [Fact]
    public void Generate_SameSeedAndParallelism_ProducesIdenticalResults()
    {
        // Arrange
        var options = CreateOptions() with
        {
            Width = 128,
            Height = 128,
            Iterations = 10_000,
            Parallelism = 4,
            Seed = 12345
        };

        var firstGenerator = new FractalGenerator(CreateRegistry());
        var secondGenerator = new FractalGenerator(CreateRegistry());

        // Act
        var firstResult = firstGenerator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);
        var secondResult = secondGenerator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(firstResult.Accumulator.HitCounts.ToArray(), secondResult.Accumulator.HitCounts.ToArray());
        Assert.Equal(firstResult.Accumulator.ColorSums.ToArray(), secondResult.Accumulator.ColorSums.ToArray());
    }

    [Fact]
    public void Generate_MoreWorkersThanIterations_CompletesSuccessfully()
    {
        // Arrange
        var options = CreateOptions() with
        {
            Width = 64,
            Height = 64,
            Iterations = 3,
            Parallelism = 4
        };

        var generator = new FractalGenerator(CreateRegistry());

        // Act
        var result = generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(3, result.Iterations);
        Assert.True(result.Accumulator.TotalHits <= 3);
    }

    [Fact]
    public void Generate_InvalidVariationPoint_RecoversAndCompletes()
    {
        // Arrange
        var generator = new FractalGenerator(_registry);

        var options = CreateOptions() with
        {
            Iterations = 100,
            AffineTransform = new AffineTransform(0.0, 0.0, 0.0, 0.0, 0.0, 0.0),
            Variations = [new WeightedVariation(VariationKind.Horseshoe, 1.0)]
        };

        // Act
        var result = generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(100, result.Iterations);
        Assert.Equal(0, result.PlottedPoints);
    }
    
    [Fact]
    public void Generate_DefaultConfiguration_DistributesPointsAcrossPixels()
    {
        var generator = new FractalGenerator(_registry);

        var options = new GenerationOptions
        {
            Width = 256,
            Height = 256,
            Iterations = 50_000,
            Seed = 5,
            Parallelism = 1
        };

        var result = generator.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        var occupiedPixels = result.Accumulator.HitCounts
            .ToArray()
            .Count(count => count > 0);

        Assert.True(occupiedPixels > 10);
    }
    
    [Fact]
    public void Generate_ParallelismGreaterThanOne_ReportsMonotonicProgress()
    {
        // Arrange
        var options = CreateOptions() with
        {
            Width = 128,
            Height = 128,
            Iterations = 10_000,
            Parallelism = 4
        };

        var generator = new FractalGenerator(CreateRegistry());
        var reportedProgress = new List<GenerationProgress>();
        var progress = new InlineProgress<GenerationProgress>(reportedProgress.Add);

        // Act
        generator.Generate(options, progress, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotEmpty(reportedProgress);
        Assert.Equal(0, reportedProgress[0].CompletedIterations);
        Assert.Equal(options.Iterations, reportedProgress[^1].CompletedIterations);

        Assert.Contains(reportedProgress, report =>
            report.CompletedIterations > 0 &&
            report.CompletedIterations < options.Iterations);

        for (var i = 1; i < reportedProgress.Count; i++)
            Assert.True(reportedProgress[i].CompletedIterations > reportedProgress[i - 1].CompletedIterations);
    }
    
    [Fact]
    public void Generate_ParallelismGreaterThanOne_CancellationRequested_ThrowsOperationCanceledException()
    {
        // Arrange
        var options = CreateOptions() with
        {
            Width = 128,
            Height = 128,
            Iterations = 100_000,
            Parallelism = 4
        };

        var generator = new FractalGenerator(CreateRegistry());

        using var cancellationTokenSource = new CancellationTokenSource();

        // Act
        var progress = new CancellingProgress(cancellationTokenSource);

        // Assert
        Assert.Throws<OperationCanceledException>(
            () => generator.Generate(
                options,
                progress,
                cancellationTokenSource.Token));
    }

    private static GenerationOptions CreateOptions(long seed = 5, long iterations = 10_000)
    {
        return new GenerationOptions
        {
            Width = 64,
            Height = 64,
            Iterations = iterations,
            Parallelism = 1,
            Seed = seed
        };
    }

    private static IVariationRegistry CreateRegistry()
    {
        IFractalVariation[] variations =
        [
            new LinearVariation(),
            new SinusoidalVariation(),
            new SphericalVariation(),
            new SwirlVariation(),
            new HorseshoeVariation(),
            new PolarVariation(),
            new HeartVariation(),
            new DiskVariation()
        ];

        return new VariationRegistry(variations);
    }

    private sealed class InlineProgress<T>(Action<T> callback) : IProgress<T>
    {
        public void Report(T value) => callback(value);
    }
    
    
    private sealed class CancellingProgress(CancellationTokenSource cancellationTokenSource)
        : IProgress<GenerationProgress>
    {
        public void Report(GenerationProgress value)
        {
            if (value.CompletedIterations > 0) cancellationTokenSource.Cancel();
        }
    }

}
