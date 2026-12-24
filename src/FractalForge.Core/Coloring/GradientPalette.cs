using FractalForge.Core.Configuration;

namespace FractalForge.Core.Coloring;

public class GradientPalette : IPalette
{
    private readonly RgbColor[] _stops;

    public PaletteKind Kind { get; }

    public GradientPalette(PaletteKind kind, params RgbColor[] stops)
    {
        ArgumentNullException.ThrowIfNull(stops);

        if (stops.Length < 2)
            throw new ArgumentException("A gradient must contain at least two color stops.", nameof(stops));

        Kind = kind;
        _stops = (RgbColor[])stops.Clone();
    }

    public RgbColor Sample(double coordinate)
    {
        if (!double.IsFinite(coordinate) || coordinate < 0.0 || coordinate > 1.0)
            throw new ArgumentOutOfRangeException(
                nameof(coordinate), "Color coordinate must be within [0, 1].");

        if (coordinate == 1.0) return _stops[^1];

        var scaledPosition = coordinate * (_stops.Length - 1);

        var lowerIndex = (int)Math.Floor(scaledPosition);
        var upperIndex = lowerIndex + 1;

        var interpolation = scaledPosition - lowerIndex;

        var first = _stops[lowerIndex];
        var second = _stops[upperIndex];

        return new RgbColor(
            Interpolate(first.R, second.R, interpolation),
            Interpolate(first.G, second.G, interpolation),
            Interpolate(first.B, second.B, interpolation));
    }

    private static byte Interpolate(byte first, byte second, double amount)
        => (byte)Math.Clamp(
            (int)Math.Round(first + (second - first) * amount, MidpointRounding.AwayFromZero),
            0, 
            255);
}
