namespace FractalForge.Core.Geometry;

public readonly record struct Point2D(double X, double Y)
{
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y);
}