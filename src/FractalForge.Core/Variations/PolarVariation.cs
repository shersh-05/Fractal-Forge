using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class PolarVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Polar;

    public bool TryApply(Point2D point, out Point2D result)
    {
        result = default;

        if (!VariationMath.TryGetRadius(point, out var radius))
            return false;

        var theta = Math.Atan2(point.Y, point.X);

        var transformed = new Point2D(
            theta / Math.PI,
            radius - 1.0);

        if (!transformed.IsFinite) return false;

        result = transformed;
        return true;
    }
}