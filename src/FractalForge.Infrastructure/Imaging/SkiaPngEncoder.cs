using System.Runtime.InteropServices;
using FractalForge.Core.Rendering;
using SkiaSharp;

namespace FractalForge.Infrastructure.Imaging;

public sealed class SkiaPngEncoder : IPngEncoder
{
    public byte[] Encode(FractalFrame frame)
    {
        var imageInfo = new SKImageInfo(frame.Width, frame.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);

        using var bitmap = new SKBitmap(imageInfo);
        var pixelsPointer = bitmap.GetPixels();

        if (pixelsPointer == IntPtr.Zero)
            throw new InvalidOperationException("Failed to allocate the bitmap pixel buffer.");

        var rgbaPixels = frame.RgbaPixels.ToArray();

        Marshal.Copy(rgbaPixels, 0, pixelsPointer, rgbaPixels.Length);

        using var image = SKImage.FromBitmap(bitmap);
        using var encodedData = image.Encode(SKEncodedImageFormat.Png, quality: 100);

        return encodedData is null 
            ? throw new InvalidOperationException("Failed to encode the image into PNG format.") 
            : encodedData.ToArray();
    }
}