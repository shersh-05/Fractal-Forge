namespace FractalForge.Core.Rendering;

public sealed class FractalFrame
{
    private readonly byte[] _rgbaPixels;
    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }

    public ReadOnlyMemory<byte> RgbaPixels => _rgbaPixels;

    internal FractalFrame(int width, int height, byte[] rgbaPixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentNullException.ThrowIfNull(rgbaPixels);

        var pixelCount = (long)width * height;

        if (pixelCount > Array.MaxLength / 4)
            throw new ArgumentOutOfRangeException(
                nameof(width), "Image dimensions exceed the maximum supported RGBA buffer size.");

        var expectedLength = (int)(pixelCount * 4);

        if (rgbaPixels.Length != expectedLength)
            throw new ArgumentException("RGBA buffer length does not match image dimensions.", nameof(rgbaPixels));

        Width = width;
        Height = height;
        Stride = checked(width * 4);

        _rgbaPixels = rgbaPixels;
    }
}