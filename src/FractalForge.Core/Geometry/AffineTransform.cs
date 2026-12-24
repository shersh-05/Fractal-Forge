namespace FractalForge.Core.Geometry;

public readonly record struct AffineTransform(double A, double B, double C, double D, double E, double F)
{
    public bool IsFinite =>
        double.IsFinite(A) &&
        double.IsFinite(B) &&
        double.IsFinite(C) &&
        double.IsFinite(D) &&
        double.IsFinite(E) &&
        double.IsFinite(F);

    public bool TryApply(Point2D point, out Point2D result)
    {
        result = new Point2D(
            A * point.X + B * point.Y + C,
            D * point.X + E * point.Y + F);

        if (result.IsFinite) return true;

        result = default;
        return false;
    }
}