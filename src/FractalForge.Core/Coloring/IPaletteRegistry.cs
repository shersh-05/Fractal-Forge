using FractalForge.Core.Configuration;

namespace FractalForge.Core.Coloring;

public interface IPaletteRegistry
{
    IReadOnlyList<PaletteKind> SupportedKinds { get; }

    IPalette Get(PaletteKind kind);
}