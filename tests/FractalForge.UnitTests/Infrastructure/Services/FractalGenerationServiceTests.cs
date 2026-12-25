using FractalForge.Core.Coloring;
using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Rendering;
using FractalForge.Infrastructure.Services;
using Xunit;

namespace FractalForge.UnitTests.Infrastructure.Services;

public sealed class FractalGenerationServiceTests
{
    [Fact]
    public void Generate_ValidOptions_ReturnsEncodedPng()
    {
        // Arrange
        var generator = new TestFractalGenerator();
        var encoder = new TestPngEncoder();
        var service = CreateService(generator, encoder);

        var options = new GenerationOptions
        {
            Palette = PaletteKind.Warm
        };

        byte[] expectedPng = [1, 2, 3, 4];

        encoder.Result = expectedPng;

        // Act
        var actualPng = service.Generate(options, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectedPng, actualPng);
        Assert.NotNull(encoder.ReceivedFrame);
        Assert.Equal(2, encoder.ReceivedFrame.Width);
        Assert.Equal(2, encoder.ReceivedFrame.Height);
    }

    [Fact]
    public void Generate_ValidOptions_PassesProgressAndCancellationTokenToGenerator()
    {
        // Arrange
        var generator = new TestFractalGenerator();
        var encoder = new TestPngEncoder();
        var service = CreateService(generator, encoder);

        var options = new GenerationOptions();

        var progress = new TestProgress();

        using var cancellationTokenSource = new CancellationTokenSource();

        var cancellationToken = cancellationTokenSource.Token;

        // Act
        service.Generate(options, progress, cancellationToken);

        // Assert
        Assert.Same(progress, generator.ReceivedProgress);
        Assert.Equal(cancellationToken, generator.ReceivedCancellationToken);
    }

    [Fact]
    public void Generate_PreCancelledToken_ThrowsOperationCanceledException()
    {
        // Arrange
        var generator = new TestFractalGenerator();
        var encoder = new TestPngEncoder();
        var service = CreateService(generator, encoder);

        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        // Act & Assert
        Assert.Throws<OperationCanceledException>(
            () => service.Generate(
                new GenerationOptions(),
                cancellationToken: cancellationTokenSource.Token));

        Assert.False(generator.WasCalled);
        Assert.False(encoder.WasCalled);
    }

    private static FractalGenerationService CreateService(
        TestFractalGenerator generator,
        TestPngEncoder encoder)
    {
        var paletteRegistry = new PaletteRegistry(
        [
            new GradientPalette(
                PaletteKind.Warm,
                new RgbColor(10, 20, 30),
                new RgbColor(240, 180, 120))
        ]);

        var renderer = new FractalRenderer(paletteRegistry);

        return new FractalGenerationService(generator, renderer, encoder);
    }

    private sealed class TestFractalGenerator : IFractalGenerator
    {
        public bool WasCalled { get; private set; }

        public IProgress<GenerationProgress>? ReceivedProgress { get; private set; }

        public CancellationToken ReceivedCancellationToken { get; private set; }

        public GenerationResult Generate(
            GenerationOptions options,
            IProgress<GenerationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            WasCalled = true;
            ReceivedProgress = progress;
            ReceivedCancellationToken = cancellationToken;

            var accumulator = new PixelAccumulator(2, 2);

            accumulator.TryAdd(0, 0, 0.5);
            accumulator.TryAdd(1, 0, 0.5);
            accumulator.TryAdd(0, 1, 0.5);
            accumulator.TryAdd(1, 1, 0.5);

            return new GenerationResult(accumulator, 4);
        }
    }

    private sealed class TestPngEncoder : IPngEncoder
    {
        public byte[] Result { get; set; } = [1, 2, 3];

        public bool WasCalled { get; private set; }

        public FractalFrame? ReceivedFrame { get; private set; }

        public byte[] Encode(FractalFrame frame)
        {
            WasCalled = true;
            ReceivedFrame = frame;

            return Result;
        }
    }

    private sealed class TestProgress : IProgress<GenerationProgress>
    {
        public void Report(GenerationProgress value) { }
    }
}
