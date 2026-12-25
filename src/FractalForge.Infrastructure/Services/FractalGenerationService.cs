
using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;
using FractalForge.Core.Rendering;

namespace FractalForge.Infrastructure.Services;

public class FractalGenerationService(
    IFractalGenerator generator,
    FractalRenderer renderer,
    IPngEncoder pngEncoder) : IFractalGenerationService
{
    public byte[] Generate(
        GenerationOptions options,
        IProgress<GenerationProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var generationResult = generator.Generate(options, progress, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var frame = renderer.Render(generationResult, options.Palette, cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        var pngBytes = pngEncoder.Encode(frame);

        cancellationToken.ThrowIfCancellationRequested();

        return pngBytes;
    }
}
