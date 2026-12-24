using FractalForge.Core.Geometry;

namespace FractalForge.Core.Variations;

internal static class VariationMath
{
    public static bool TryGetRadius(Point2D point, out double radius)
    {
        radius = 0.0;

        if (!point.IsFinite) return false;

        var absX = Math.Abs(point.X);
        var absY = Math.Abs(point.Y);
        var max = Math.Max(absX, absY);

        if (max == 0.0) return true;

        var normalizedX = absX / max;
        var normalizedY = absY / max;

        radius = max * Math.Sqrt(normalizedX * normalizedX + normalizedY * normalizedY);

        return double.IsFinite(radius);
    }
}