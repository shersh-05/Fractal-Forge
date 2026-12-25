using FractalForge.Core.Random;
using Xunit;

namespace FractalForge.UnitTests.Core.Random;

public sealed class SplitMix64RandomSourceTests
{
    [Fact]
    public void NextUInt64_SameSeed_ProducesSameSequence()
    {
        // Arrange
        var first = new SplitMix64RandomSource(5);
        var second = new SplitMix64RandomSource(5);

        // Act & Assert
        for (var i = 0; i < 100; i++)
            Assert.Equal(first.NextUInt64(), second.NextUInt64());
    }

    [Fact]
    public void NextUInt64_SeedFive_ProducesExpectedSequence()
    {
        // Arrange
        var random = new SplitMix64RandomSource(5);
        ulong[] expected =
        [
            0x63033B0CA389C35AUL,
            0xC097314D939736F8UL,
            0x3B92D3F0106BC147UL,
            0x196E4EC2DA05B945UL,
            0x301E278FAA015DC5UL
        ];

        // Act
        var actual = expected
            .Select(_ => random.NextUInt64())
            .ToArray();

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void NextUInt64_DifferentSeeds_ProduceDifferentSequences()
    {
        // Arrange
        var first = new SplitMix64RandomSource(5);
        var second = new SplitMix64RandomSource(6);

        // Act
        var firstValue = first.NextUInt64();
        var secondValue = second.NextUInt64();

        // Assert
        Assert.NotEqual(firstValue, secondValue);
    }

    [Fact]
    public void NextDouble_ReturnsValuesInRange()
    {
        // Arrange
        var random = new SplitMix64RandomSource(5);

        // Act & Assert
        for (var i = 0; i < 10000; i++)
        {
            var value = random.NextDouble();

            Assert.True(double.IsFinite(value));
            Assert.InRange(value, 0.0, Math.BitDecrement(1.0));
        }
    }

    [Fact]
    public void NextInt32_ReturnsValuesWithinSpecifiedRange()
    {
        // Arrange
        const int exclusiveMax = 7;
        var random = new SplitMix64RandomSource(5);

        // Act & Assert
        for (var i = 0; i < 10000; i++)
        {
            var value = random.NextInt32(exclusiveMax);

            Assert.InRange(value, 0, exclusiveMax - 1);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NextInt32_InvalidUpperBound_ThrowsException(int exclusiveMax)
    {
        // Arrange
        var random = new SplitMix64RandomSource(5);

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => random.NextInt32(exclusiveMax));
    }

    [Fact]
    public void DeriveWorkerSeed_SameInputs_ReturnsSameSeed()
    {
        // Act
        var first = SplitMix64RandomSource.DeriveWorkerSeed(5, 2);
        var second = SplitMix64RandomSource.DeriveWorkerSeed(5, 2);

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void DeriveWorkerSeed_DifferentWorkers_ReturnsDifferentSeeds()
    {
        // Act
        var seeds = Enumerable.Range(0, 8)
            .Select(index => SplitMix64RandomSource.DeriveWorkerSeed(5, index))
            .ToArray();

        // Assert
        Assert.Equal(seeds.Length, seeds.Distinct().Count());
    }

    [Fact]
    public void DeriveWorkerSeed_NegativeWorkerIndex_ThrowsException()
    {
        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SplitMix64RandomSource.DeriveWorkerSeed(5, -1));
    }
}