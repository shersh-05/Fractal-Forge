using FractalForge.Core.Rendering;
using Xunit;

namespace FractalForge.UnitTests.Core.Rendering;

public sealed class PixelAccumulatorTests
{
    [Fact]
    public void Constructor_ValidDimensions_CreatesAccumulator()
    {
        // Arrange & Act
        var accumulator = new PixelAccumulator(1920, 1080);

        // Assert
        Assert.Equal(1920, accumulator.Width);
        Assert.Equal(1080, accumulator.Height);
        Assert.Equal(0, accumulator.TotalHits);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    [InlineData(-1, 100)]
    [InlineData(100, -1)]
    public void Constructor_InvalidDimensions_ThrowsException(int width, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PixelAccumulator(width, height));
    }

    [Fact]
    public void TryAdd_ValidPoint_IncrementsHitCount()
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);

        // Act
        var result = accumulator.TryAdd(5, 5, 0.5);

        // Assert
        Assert.True(result);
        Assert.Equal(1, accumulator.GetHitCount(5, 5));
        Assert.Equal(1, accumulator.TotalHits);
    }

    [Fact]
    public void TryAdd_SamePixelMultipleTimes_AccumulatesColor()
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);

        // Act
        accumulator.TryAdd(2, 3, 0.2);
        accumulator.TryAdd(2, 3, 0.4);
        accumulator.TryAdd(2, 3, 0.6);

        // Assert
        Assert.Equal(3, accumulator.GetHitCount(2, 3));
        Assert.Equal(0.4, accumulator.GetAverageColor(2, 3), precision: 12);
    }

    [Fact]
    public void TryAdd_OutOfBoundsPoint_DoesNotModifyAccumulator()
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);

        // Act
        var result = accumulator.TryAdd(10, 5, 0.5);

        // Assert
        Assert.False(result);
        Assert.Equal(0, accumulator.TotalHits);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void TryAdd_InvalidColorCoordinate_ThrowsException(double colorCoordinate)
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => accumulator.TryAdd(5, 5, colorCoordinate));
    }

    [Fact]
    public void GetAverageColor_EmptyPixel_ReturnsZero()
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);

        // Act
        var result = accumulator.GetAverageColor(5, 5);

        // Assert
        Assert.Equal(0.0, result);
    }

    [Fact]
    public void GetHitCount_OutOfBounds_ThrowsException()
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => accumulator.GetHitCount(10, 5));
    }

    [Fact]
    public void MergeFrom_ValidAccumulators_MergesData()
    {
        // Arrange
        var first = new PixelAccumulator(10, 10);
        var second = new PixelAccumulator(10, 10);
        first.TryAdd(2, 3, 0.2);
        first.TryAdd(2, 3, 0.4);
        second.TryAdd(2, 3, 0.6);
        second.TryAdd(5, 5, 0.8);

        // Act
        first.MergeFrom(second);

        // Assert
        Assert.Equal(4, first.TotalHits);
        Assert.Equal(3, first.GetHitCount(2, 3));
        Assert.Equal(1, first.GetHitCount(5, 5));
        Assert.Equal(0.4, first.GetAverageColor(2, 3), precision: 12);
        Assert.Equal(0.8, first.GetAverageColor(5, 5), precision: 12);
    }

    [Fact]
    public void MergeFrom_DifferentDimensions_ThrowsException()
    {
        // Arrange
        var first = new PixelAccumulator(10, 10);
        var second = new PixelAccumulator(20, 20);

        // Act & Assert
        Assert.Throws<ArgumentException>(() => first.MergeFrom(second));
    }

    [Fact]
    public void HitCounts_ReturnsReadOnlyMemory()
    {
        // Arrange
        var accumulator = new PixelAccumulator(10, 10);
        accumulator.TryAdd(2, 3, 0.5);

        // Act
        var hitCounts = accumulator.HitCounts;

        // Assert
        Assert.Equal(1, hitCounts.Span[3 * 10 + 2]);
    }
}
