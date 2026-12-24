using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class LinearVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Linear;

    public bool TryApply(Point2D point, out Point2D result)
    {
        if (!point.IsFinite)
        {
            result = default;
            return false;
        }

        result = point;
        return true;
    }
}