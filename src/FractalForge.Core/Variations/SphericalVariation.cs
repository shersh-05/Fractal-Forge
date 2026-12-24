using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class SphericalVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Spherical;

    public bool TryApply(Point2D point, out Point2D result)
    {
        result = default;

        if (!point.IsFinite) return false;

        var radiusSquared = point.X * point.X + point.Y * point.Y;

        if (!double.IsFinite(radiusSquared) || radiusSquared <= 0.0)
            return false;

        var transformed = new Point2D(
            point.X / radiusSquared,
            point.Y / radiusSquared);

        if (!transformed.IsFinite) return false;

        result = transformed;
        return true;
    }
}