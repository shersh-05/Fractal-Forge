using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class SwirlVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Swirl;

    public bool TryApply(Point2D point, out Point2D result)
    {
        result = default;

        if (!point.IsFinite) return false;

        var radiusSquared = point.X * point.X + point.Y * point.Y;

        if (!double.IsFinite(radiusSquared)) return false;

        var sin = Math.Sin(radiusSquared);
        var cos = Math.Cos(radiusSquared);

        var transformed = new Point2D(
            point.X * sin - point.Y * cos,
            point.X * cos + point.Y * sin);

        if (!transformed.IsFinite) return false;

        result = transformed;
        return true;
    }
}