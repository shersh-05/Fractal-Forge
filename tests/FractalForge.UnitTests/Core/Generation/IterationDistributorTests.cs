using FractalForge.Core.Generation;
using Xunit;

namespace FractalForge.UnitTests.Core.Generation;

public class IterationDistributorTests
{
    [Theory]
    [InlineData(1000, 1, new long[] { 1000 })]
    [InlineData(1000, 2, new long[] { 500, 500 })]
    [InlineData(1000, 3, new long[] { 334, 333, 333 })]
    [InlineData(1001, 3, new long[] { 334, 334, 333 })]
    [InlineData(5, 10, new long[] { 1, 1, 1, 1, 1, 0, 0, 0, 0, 0 })]
    [InlineData(0, 3, new long[] { 0, 0, 0 })]
    public void Distribute_ShouldReturnExpectedDistribution(long totalIterations, int workerCount, long[] expected)
    {
        // Act
        var result = IterationDistributor.Distribute(
            totalIterations,
            workerCount);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Distribute_ShouldThrow_WhenTotalIterationsIsNegative() 
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => IterationDistributor.Distribute(-1, 2));

    [Fact]
    public void Distribute_ShouldThrow_WhenWorkerCountIsZero() 
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => IterationDistributor.Distribute(100, 0));

    [Fact]
    public void Distribute_ShouldThrow_WhenWorkerCountIsNegative()
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => IterationDistributor.Distribute(100, -1));

    [Fact]
    public void Distribute_ShouldPreserveTotalIterationCount()
    {
        const long totalIterations = 1234567;
        const int workerCount = 17;

        var result = IterationDistributor.Distribute(totalIterations, workerCount);

        Assert.Equal(totalIterations, result.Sum());
    }
}