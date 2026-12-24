using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class SinusoidalVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Sinusoidal;

    public bool TryApply(Point2D point, out Point2D result)
    {
        if (!point.IsFinite)
        {
            result = default;
            return false;
        }

        var transformed = new Point2D(
            Math.Sin(point.X),
            Math.Sin(point.Y));

        if (!transformed.IsFinite)
        {
            result = default;
            return false;
        }

        result = transformed;
        return true;
    }
}