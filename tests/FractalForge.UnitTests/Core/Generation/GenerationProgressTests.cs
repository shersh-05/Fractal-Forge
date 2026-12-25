using FractalForge.Core.Generation;
using Xunit;

namespace FractalForge.UnitTests.Core.Generation;

public sealed class GenerationProgressTests
{
    [Fact]
    public void Constructor_ValidValues_CreatesProgress()
    {
        var progress = new GenerationProgress(25, 100);

        Assert.Equal(25, progress.CompletedIterations);
        Assert.Equal(100, progress.TotalIterations);
        Assert.Equal(25.0, progress.Percentage);
        Assert.False(progress.IsCompleted);
    }

    [Fact]
    public void Constructor_ZeroCompletedIterations_ReturnsZeroPercentage()
    {
        var progress = new GenerationProgress(0, 100);

        Assert.Equal(0.0, progress.Percentage);
        Assert.False(progress.IsCompleted);
    }

    [Fact]
    public void Constructor_AllIterationsCompleted_Returns100Percent()
    {
        var progress = new GenerationProgress(100, 100);

        Assert.Equal(100.0, progress.Percentage);
        Assert.True(progress.IsCompleted);
    }

    [Fact]
    public void Constructor_MaxLongValues_CalculatesPercentage()
    {
        var progress = new GenerationProgress( long.MaxValue, long.MaxValue);

        Assert.Equal(100.0, progress.Percentage);
        Assert.True(progress.IsCompleted);
    }

    [Fact]
    public void Constructor_ZeroTotalIterations_ThrowsException()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => new GenerationProgress(0, 0));

    [Fact]
    public void Constructor_NegativeTotalIterations_ThrowsException()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => new GenerationProgress(0, -1));

    [Fact]
    public void Constructor_NegativeCompletedIterations_ThrowsException()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => new GenerationProgress(-1, 100));

    [Fact]
    public void Constructor_CompletedExceedsTotal_ThrowsException()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => new GenerationProgress(101, 100));
}
