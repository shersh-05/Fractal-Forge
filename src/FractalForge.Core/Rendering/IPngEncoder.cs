namespace FractalForge.Core.Rendering;

public interface IPngEncoder
{
    byte[] Encode(FractalFrame frame);
}