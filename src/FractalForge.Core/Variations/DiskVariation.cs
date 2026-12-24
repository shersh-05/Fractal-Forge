using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

public sealed class DiskVariation : IFractalVariation
{
    public VariationKind Kind => VariationKind.Disk;

    public bool TryApply(Point2D point, out Point2D result)
    {
        result = default;

        if (!VariationMath.TryGetRadius(point, out var radius))
            return false;

        var theta = Math.Atan2(point.Y, point.X);
        var angularFactor = theta / Math.PI;
        var radialAngle = Math.PI * radius;

        var transformed = new Point2D(
            angularFactor * Math.Sin(radialAngle),
            angularFactor * Math.Cos(radialAngle));

        if (!transformed.IsFinite) return false;

        result = transformed;
        return true;
    }
}