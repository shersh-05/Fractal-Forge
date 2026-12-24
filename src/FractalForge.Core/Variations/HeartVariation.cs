using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class HeartVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Heart;

    public bool TryApply(Point2D point, out Point2D result)
    {
        result = default;

        if (!VariationMath.TryGetRadius(point, out var radius))
            return false;

        var theta = Math.Atan2(point.Y, point.X);
        var angle = theta * radius;

        var transformed = new Point2D(
            radius * Math.Sin(angle),
            -radius * Math.Cos(angle));

        if (!transformed.IsFinite) return false;

        result = transformed;
        return true;
    }
}