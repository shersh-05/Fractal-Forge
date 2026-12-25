using FractalForge.Core.Coloring;
using FractalForge.Core.Configuration;
using Xunit;

namespace FractalForge.UnitTests.Core.Coloring;

public sealed class PaletteRegistryTests
{
    [Theory]
    [InlineData(PaletteKind.Warm)]
    [InlineData(PaletteKind.Cold)]
    [InlineData(PaletteKind.Neon)]
    [InlineData(PaletteKind.Pastel)]
    [InlineData(PaletteKind.Mono)]
    public void CreateDefault_ContainsAllPalettes(PaletteKind kind)
    {
        var registry = CreateRegistry();

        var palette = registry.Get(kind);

        Assert.NotNull(palette);
        Assert.Equal(kind, palette.Kind);
    }

    [Fact]
    public void Get_UnknownKind_ThrowsException()
    {
        var registry = CreateRegistry();

        Assert.Throws<ArgumentOutOfRangeException>(() => registry.Get((PaletteKind)999));
    }

    [Fact]
    public void Constructor_DuplicatePalette_ThrowsException()
    {
        var first = new GradientPalette(
            PaletteKind.Warm,
            new RgbColor(0, 0, 0),
            new RgbColor(255, 255, 255));

        var second = new GradientPalette(
            PaletteKind.Warm,
            new RgbColor(10, 10, 10),
            new RgbColor(200, 200, 200));

        Assert.Throws<InvalidOperationException>(
            () => new PaletteRegistry([first, second]));
    }
    
    [Fact]
    public void Get_UnregisteredPalette_ThrowsNotSupportedException()
    {
        var registry = new PaletteRegistry(
        [
            new GradientPalette(
                PaletteKind.Warm,
                new RgbColor(0, 0, 0),
                new RgbColor(255, 255, 255))
        ]);

        Assert.Throws<NotSupportedException>(() => registry.Get(PaletteKind.Cold));
    }

    [Fact]
    public void SupportedKinds_ReturnsRegisteredKinds()
    {
        var registry = CreateRegistry();

        Assert.Equal(Enum.GetValues<PaletteKind>(), registry.SupportedKinds);
    }
    
    private static PaletteRegistry CreateRegistry()
    {
        return new PaletteRegistry(
        [
            new GradientPalette(
                PaletteKind.Warm,
                new RgbColor(0, 0, 0),
                new RgbColor(255, 255, 255)),

            new GradientPalette(
                PaletteKind.Cold,
                new RgbColor(0, 0, 0),
                new RgbColor(0, 0, 255)),

            new GradientPalette(
                PaletteKind.Neon,
                new RgbColor(0, 0, 0),
                new RgbColor(255, 0, 255)),

            new GradientPalette(
                PaletteKind.Pastel,
                new RgbColor(255, 255, 255),
                new RgbColor(255, 200, 200)),

            new GradientPalette(
                PaletteKind.Mono,
                new RgbColor(0, 0, 0),
                new RgbColor(255, 255, 255))
        ]);
    }
}