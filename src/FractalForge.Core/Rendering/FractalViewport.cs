using FractalForge.Core.Geometry;

namespace FractalForge.Core.Rendering;

public class FractalViewport
{
    public const double DefaultVerticalSpan = 4.0;
    public const double DefaultPadding = 0.05;

    public int Width { get; }
    public int Height { get; }
    public double MinX { get; }
    public double MaxX { get; }
    public double MinY { get; }
    public double MaxY { get; }
    
    public double WorldWidth => MaxX - MinX;
    public double WorldHeight => MaxY - MinY;

    public FractalViewport(int width, int height, double minX, double maxX, double minY, double maxY)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        if (!double.IsFinite(minX) || !double.IsFinite(maxX) || !double.IsFinite(minY) || !double.IsFinite(maxY))
            throw new ArgumentException("Viewport boundaries must be finite.");

        if (minX >= maxX)
            throw new ArgumentException("MinX must be less than MaxX.");

        if (minY >= maxY)
            throw new ArgumentException("MinY must be less than MaxY.");

        var worldWidth = maxX - minX;
        var worldHeight = maxY - minY;

        if (!double.IsFinite(worldWidth) || !double.IsFinite(worldHeight))
            throw new ArgumentException("Viewport dimensions must be finite.");

        var centerX = minX + worldWidth / 2.0;
        var centerY = minY + worldHeight / 2.0;

        var imageAspectRatio = width / (double)height;
        var worldAspectRatio = worldWidth / worldHeight;

        if (!double.IsFinite(worldAspectRatio))
            throw new ArgumentException("Viewport aspect ratio must be finite.");

        if (worldAspectRatio < imageAspectRatio)
        {
            worldWidth = worldHeight * imageAspectRatio;

            if (!double.IsFinite(worldWidth))
                throw new ArgumentOutOfRangeException(nameof(width), "Adjusted viewport width is too large.");

            minX = centerX - worldWidth / 2.0;
            maxX = centerX + worldWidth / 2.0;
        }
        else if (worldAspectRatio > imageAspectRatio)
        {
            worldHeight = worldWidth / imageAspectRatio;

            if (!double.IsFinite(worldHeight))
                throw new ArgumentOutOfRangeException(nameof(height), "Adjusted viewport height is too large.");

            minY = centerY - worldHeight / 2.0;
            maxY = centerY + worldHeight / 2.0;
        }

        if (!double.IsFinite(minX) || !double.IsFinite(maxX) || !double.IsFinite(minY) || !double.IsFinite(maxY) ||
            minX >= maxX || minY >= maxY)
            throw new ArgumentException("Adjusted viewport boundaries are invalid.");

        Width = width;
        Height = height;

        MinX = minX;
        MaxX = maxX;
        MinY = minY;
        MaxY = maxY;
    }

    public static FractalViewport CreateDefault(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        var halfHeight = DefaultVerticalSpan / 2.0;
        var halfWidth = halfHeight * width / height;

        return new FractalViewport(width, height, -halfWidth, halfWidth, -halfHeight, halfHeight);
    }

    public static FractalViewport CreateFromBounds(int width, int height, double minX, double maxX, double minY,
        double maxY, double padding = DefaultPadding)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        if (!double.IsFinite(minX) || !double.IsFinite(maxX) || !double.IsFinite(minY) || !double.IsFinite(maxY))
            throw new ArgumentException("Fractal boundaries must be finite.");

        if (minX > maxX || minY > maxY)
            throw new ArgumentException("Fractal boundaries are invalid.");

        if (!double.IsFinite(padding) || padding < 0 || padding > 1)
            throw new ArgumentOutOfRangeException(nameof(padding), "Padding must be between 0 and 1.");

        var spanX = maxX - minX;
        var spanY = maxY - minY;

        if (!double.IsFinite(spanX) || !double.IsFinite(spanY))
            throw new ArgumentException("Fractal dimensions must be finite.");

        if (spanX == 0 && spanY == 0)
            return CreateDefault(width, height);

        var centerX = minX + spanX / 2.0;
        var centerY = minY + spanY / 2.0;

        var aspectRatio = width / (double)height;

        var requiredHeight = Math.Max(spanY, spanX / aspectRatio);

        var worldHeight = requiredHeight * (1.0 + 2.0 * padding);
        var worldWidth = worldHeight * aspectRatio;

        if (!double.IsFinite(worldHeight) || !double.IsFinite(worldWidth) || worldHeight <= 0 || worldWidth <= 0)
            throw new ArgumentException("Calculated viewport dimensions are invalid.");

        var halfWidth = worldWidth / 2.0;
        var halfHeight = worldHeight / 2.0;

        var viewportMinX = centerX - halfWidth;
        var viewportMaxX = centerX + halfWidth;
        var viewportMinY = centerY - halfHeight;
        var viewportMaxY = centerY + halfHeight;

        return new FractalViewport(width, height, viewportMinX, viewportMaxX, viewportMinY, viewportMaxY);
    }

    public bool TryMap(Point2D point, out int pixelX, out int pixelY)
    {
        pixelX = 0;
        pixelY = 0;

        if (!point.IsFinite)
            return false;

        if (point.X < MinX || point.X > MaxX || point.Y < MinY || point.Y > MaxY)
            return false;

        var normalizedX = (point.X - MinX) / WorldWidth;
        var normalizedY = (MaxY - point.Y) / WorldHeight;

        if (!double.IsFinite(normalizedX) || !double.IsFinite(normalizedY))
            return false;

        var scaledX = normalizedX * Width;
        var scaledY = normalizedY * Height;

        pixelX = (int)Math.Floor(Math.Min(scaledX, Width - 1.0));
        pixelY = (int)Math.Floor(Math.Min(scaledY, Height - 1.0));

        return true;
    }
}