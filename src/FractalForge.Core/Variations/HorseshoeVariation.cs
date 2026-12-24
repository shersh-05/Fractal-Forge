using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class HorseshoeVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Horseshoe;

    public bool TryApply(Point2D point, out Point2D result)
    {
        result = default;

        if (!point.IsFinite) return false;

        var radiusSquared = point.X * point.X + point.Y * point.Y;

        if (!double.IsFinite(radiusSquared) || radiusSquared <= 0.0)
            return false;

        var radius = Math.Sqrt(radiusSquared);

        var transformed = new Point2D(
            ((point.X - point.Y) * (point.X + point.Y)) / radius,
            (2.0 * point.X * point.Y) / radius);

        if (!transformed.IsFinite) return false;

        result = transformed;
        return true;
    }
}