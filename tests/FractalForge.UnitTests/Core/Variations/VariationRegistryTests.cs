using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Variations;

public sealed class VariationRegistryTests
{
    [Fact]
    public void Constructor_ValidVariations_CreatesRegistry()
    {
        // Arrange & Act
        var registry = CreateRegistry();

        // Assert
        Assert.Equal(2, registry.SupportedKinds.Count);
    }

    [Fact]
    public void Constructor_NullVariations_ThrowsArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => new VariationRegistry(null!));

    [Fact]
    public void Constructor_EmptyVariations_CreatesEmptyRegistry()
    {
        // Arrange
        IFractalVariation[] variations = [];

        // Act
        var registry = new VariationRegistry(variations);

        // Assert
        Assert.Empty(registry.SupportedKinds);
    }

    [Fact]
    public void Constructor_DuplicateKinds_ThrowsInvalidOperationException()
    {
        // Arrange
        IFractalVariation[] variations =
        [
            new LinearVariation(),
            new AnotherLinearVariation()
        ];

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => new VariationRegistry(variations));
    }

    [Fact]
    public void Constructor_UndefinedKind_ThrowsInvalidOperationException()
    {
        // Arrange
        IFractalVariation[] variations = [new InvalidVariation()];

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => new VariationRegistry(variations));
    }

    [Fact]
    public void Get_RegisteredKind_ReturnsCorrectImplementation()
    {
        // Arrange
        var registry = CreateRegistry();

        // Act
        var result = registry.Get(VariationKind.Linear);

        // Assert
        Assert.IsType<LinearVariation>(result);
    }

    [Fact]
    public void Get_ReturnsSameRegisteredInstance()
    {
        // Arrange
        var variation = new LinearVariation();
        var registry = new VariationRegistry( [variation]);

        // Act
        var result = registry.Get(VariationKind.Linear);

        // Assert
        Assert.Same(variation, result);
    }

    [Fact]
    public void Get_UnregisteredKind_ThrowsNotSupportedException()
    {
        // Arrange
        var registry = CreateRegistry();

        // Act & Assert
        Assert.Throws<NotSupportedException>(() => registry.Get(VariationKind.Swirl));
    }

    [Fact]
    public void Get_UndefinedKind_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var registry = CreateRegistry();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => registry.Get((VariationKind)999));
    }

    [Fact]
    public void SupportedKinds_ContainsAllRegisteredKinds()
    {
        // Arrange
        var registry = CreateRegistry();

        // Act
        var result = registry.SupportedKinds;

        // Assert
        Assert.Contains(VariationKind.Linear, result);
        Assert.Contains(VariationKind.Sinusoidal, result);
    }

    [Fact]
    public void SupportedKinds_CannotBeModified()
    {
        // Arrange
        var registry = CreateRegistry();

        // Act & Assert
        var kinds = Assert.IsType<IList<VariationKind>>(registry.SupportedKinds, exactMatch: false);
        Assert.Throws<NotSupportedException>(() => kinds.Add(VariationKind.Swirl));
    }

    private static VariationRegistry CreateRegistry()
    {
        IFractalVariation[] variations =
        [
            new LinearVariation(),
            new SinusoidalVariation()
        ];

        return new VariationRegistry(variations);
    }

    private sealed class AnotherLinearVariation : IFractalVariation
    {
        public VariationKind Kind => VariationKind.Linear;

        public bool TryApply(Point2D point, out Point2D result)
        {
            result = point;
            return true;
        }
    }

    private sealed class InvalidVariation : IFractalVariation
    {
        public VariationKind Kind => (VariationKind)999;

        public bool TryApply(Point2D point, out Point2D result)
        {
            result = point;
            return true;
        }
    }
}
