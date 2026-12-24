using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public interface IFractalVariation
{
    VariationKind Kind { get; }
    bool TryApply(Point2D point, out Point2D result);
}