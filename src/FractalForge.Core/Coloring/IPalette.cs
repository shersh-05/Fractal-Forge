using FractalForge.Core.Configuration;

namespace FractalForge.Core.Coloring;

public interface IPalette
{
    PaletteKind Kind { get; }
    RgbColor Sample(double coordinate);
}