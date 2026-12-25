using FractalForge.Core.Generation;
using FractalForge.Core.Rendering;
using Xunit;

namespace FractalForge.UnitTests.Core.Generation;

public sealed class GenerationResultTests
{
    [Fact]
    public void Constructor_ValidValues_CreatesResult()
    {
        // Arrange
        var accumulator = new PixelAccumulator(100, 100);

        accumulator.TryAdd(10, 10, 0.5);
        accumulator.TryAdd(20, 20, 0.7);

        // Act
        var result = new GenerationResult(accumulator, 1000);

        // Assert
        Assert.Same(accumulator, result.Accumulator);
        Assert.Equal(100, result.Width);
        Assert.Equal(100, result.Height);
        Assert.Equal(1000, result.Iterations);
        Assert.Equal(2, result.PlottedPoints);
    }

    [Fact]
    public void Constructor_EmptyAccumulator_ReturnsZeroPlottedPoints()
    {
        // Arrange
        var accumulator = new PixelAccumulator(100, 100);

        // Act
        var result = new GenerationResult(accumulator, 1000);

        // Assert
        Assert.Equal(0, result.PlottedPoints);
    }

    [Fact]
    public void Constructor_ZeroIterations_ThrowsException()
    {
        // Arrange
        var accumulator = new PixelAccumulator(100, 100);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new GenerationResult(accumulator, 0));
    }

    [Fact]
    public void Constructor_NegativeIterations_ThrowsException()
    {
        // Arrange
        var accumulator = new PixelAccumulator(100, 100);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new GenerationResult(accumulator, -1));
    }
}