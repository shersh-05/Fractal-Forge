namespace FractalForge.Core.Rendering;

public class PixelAccumulator
{
    private readonly long[] _hitCounts;
    private readonly double[] _colorSums;

    public int Width { get; }
    public int Height { get; }
    public long TotalHits { get; private set; }

    public ReadOnlyMemory<long> HitCounts => _hitCounts;
    public ReadOnlyMemory<double> ColorSums => _colorSums;

    public PixelAccumulator(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        var pixelCount = (long)width * height;

        if (pixelCount > Array.MaxLength)
            throw new ArgumentOutOfRangeException(
                nameof(width), "Image dimensions exceed the maximum supported array size.");

        Width = width;
        Height = height;
        _hitCounts = new long[(int)pixelCount];
        _colorSums = new double[(int)pixelCount];
    }

    public bool TryAdd(int x, int y, double colorCoordinate)
    {
        if (!double.IsFinite(colorCoordinate) || colorCoordinate < 0.0 || colorCoordinate > 1.0)
            throw new ArgumentOutOfRangeException(
                nameof(colorCoordinate), "Color coordinate must be finite and in the range [0, 1].");

        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
            return false;

        var index = GetIndex(x, y);

        _hitCounts[index] = checked(_hitCounts[index] + 1);
        _colorSums[index] += colorCoordinate;
        TotalHits = checked(TotalHits + 1);

        return true;
    }

    public long GetHitCount(int x, int y) => _hitCounts[GetIndex(x, y)];

    public double GetAverageColor(int x, int y)
    {
        var index = GetIndex(x, y);
        var hitCount = _hitCounts[index];

        if (hitCount == 0) return 0.0;

        return _colorSums[index] / hitCount;
    }

    public void MergeFrom(PixelAccumulator other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Width != other.Width || Height != other.Height)
            throw new ArgumentException(
                "Accumulators must have identical dimensions.", nameof(other));

        for (var i = 0; i < _hitCounts.Length; i++)
        {
            _hitCounts[i] = checked(_hitCounts[i] + other._hitCounts[i]);
            _colorSums[i] += other._colorSums[i];
        }

        TotalHits = checked(TotalHits + other.TotalHits);
    }

    private int GetIndex(int x, int y)
    {
        if ((uint)x >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(y));

        return y * Width + x;
    }
}