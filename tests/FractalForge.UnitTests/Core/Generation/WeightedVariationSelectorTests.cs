using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Random;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Generation;

public sealed class WeightedVariationSelectorTests
{
    [Theory]
    [InlineData(0.0, VariationKind.Linear)]
    [InlineData(0.25, VariationKind.Linear)]
    [InlineData(0.5, VariationKind.Linear)]
    [InlineData(0.6, VariationKind.Sinusoidal)]
    [InlineData(0.9, VariationKind.Sinusoidal)]
    public void Select_RandomValue_ReturnsExpectedVariation(double value, VariationKind expectedKind)
    {
        // Arrange
        var selector = CreateSelector();
        var random = new FixedRandomSource(value);

        // Act
        var result = selector.Select(random);

        // Assert
        Assert.Equal(expectedKind, result.Kind);
    }

    [Fact]
    public void Select_ValueAtBoundary_ReturnsNextVariation()
    {
        // Arrange
        var selector = CreateSelector();

        const double boundary = 1.0 / 1.8;
        var random = new FixedRandomSource(boundary);

        // Act
        var result = selector.Select(random);

        // Assert
        Assert.Equal(VariationKind.Sinusoidal, result.Kind);
    }

    [Fact]
    public void Select_ValueNearOne_ReturnsLastVariation()
    {
        // Arrange
        var selector = CreateSelector();
        var random = new FixedRandomSource(Math.BitDecrement(1.0));

        // Act
        var result = selector.Select(random);

        // Assert
        Assert.Equal(VariationKind.Sinusoidal, result.Kind);
    }

    [Fact]
    public void Select_ReturnsSameInstanceAsRegistry()
    {
        // Arrange
        var registry = CreateRegistry();
        var selector = CreateSelector(registry);
        var expected = registry.Get(VariationKind.Linear);
        var random = new FixedRandomSource(0.0);

        // Act
        var result = selector.Select(random);

        // Assert
        Assert.Same(expected, result);
    }

    [Fact]
    public void Select_SameSeed_ProducesSameSequence()
    {
        // Arrange
        var selector = CreateSelector();
        var firstRandom = new SplitMix64RandomSource(5);
        var secondRandom = new SplitMix64RandomSource(5);

        // Act
        var firstSequence = Enumerable
            .Range(0, 1000)
            .Select(_ => selector.Select(firstRandom).Kind)
            .ToArray();

        var secondSequence = Enumerable
            .Range(0, 1000)
            .Select(_ => selector.Select(secondRandom).Kind)
            .ToArray();

        // Assert
        Assert.Equal(firstSequence, secondSequence);
    }

    [Fact]
    public void Constructor_EmptyVariations_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new WeightedVariationSelector( [], CreateRegistry()));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_InvalidWeight_ThrowsArgumentException(double weight)
    {
        WeightedVariation[] variations = [new(VariationKind.Linear, weight)];

        Assert.Throws<ArgumentException>(() => new WeightedVariationSelector(variations, CreateRegistry()));
    }

    [Fact]
    public void Constructor_UnknownVariation_ThrowsArgumentException()
    {
        WeightedVariation[] variations = [new((VariationKind)999, 1.0)];

        Assert.Throws<ArgumentException>(() => new WeightedVariationSelector(variations, CreateRegistry()));
    }

    [Fact]
    public void Constructor_DuplicateVariations_ThrowsArgumentException()
    {
        WeightedVariation[] variations =
        [
            new(VariationKind.Linear, 1.0),
            new(VariationKind.Linear, 2.0)
        ];

        Assert.Throws<ArgumentException>(() => new WeightedVariationSelector(variations, CreateRegistry()));
    }

    [Fact]
    public void Constructor_UnsupportedVariation_ThrowsNotSupportedException()
    {
        WeightedVariation[] variations = [new(VariationKind.Swirl, 1.0)];

        Assert.Throws<NotSupportedException>(() => new WeightedVariationSelector(variations, CreateRegistry()));
    }

    [Fact]
    public void Constructor_OverflowingTotalWeight_ThrowsArgumentException()
    {
        WeightedVariation[] variations =
        [
            new(VariationKind.Linear, double.MaxValue),
            new(VariationKind.Sinusoidal, double.MaxValue)
        ];

        Assert.Throws<ArgumentException>(() => new WeightedVariationSelector(variations, CreateRegistry()));
    }

    [Fact]
    public void Constructor_NullRegistry_ThrowsArgumentNullException()
    {
        WeightedVariation[] variations =
        [
            new(VariationKind.Linear, 1.0)
        ];

        Assert.Throws<ArgumentNullException>(() => new WeightedVariationSelector(variations, null!));
    }

    [Fact]
    public void Select_NullRandom_ThrowsArgumentNullException()
    {
        var selector = CreateSelector();

        Assert.Throws<ArgumentNullException>(() => selector.Select(null!));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Select_InvalidRandomValue_ThrowsInvalidOperationException(double value)
    {
        var selector = CreateSelector();
        var random = new FixedRandomSource(value);

        Assert.Throws<InvalidOperationException>(() => selector.Select(random));
    }

    private static WeightedVariationSelector CreateSelector(IVariationRegistry? registry = null)
    {
        WeightedVariation[] variations =
        [
            new(VariationKind.Linear, 1.0),
            new(VariationKind.Sinusoidal, 0.8)
        ];

        return new WeightedVariationSelector(variations, registry ?? CreateRegistry());
    }

    private static IVariationRegistry CreateRegistry()
    {
        IFractalVariation[] variations =
        [
            new LinearVariation(),
            new SinusoidalVariation()
        ];

        return new VariationRegistry(variations);
    }

    private sealed class FixedRandomSource(double value) : IRandomSource
    {
        public ulong NextUInt64()
        {
            throw new NotSupportedException();
        }

        public int NextInt32(int exclusiveMax)
        {
            throw new NotSupportedException();
        }

        public double NextDouble() => value;
    }
}
