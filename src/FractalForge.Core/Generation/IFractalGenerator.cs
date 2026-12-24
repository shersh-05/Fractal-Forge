using FractalForge.Core.Configuration;

namespace FractalForge.Core.Generation;

public interface IFractalGenerator
{
    GenerationResult Generate(
        GenerationOptions options,
        IProgress<GenerationProgress>? progress = null,
        CancellationToken cancellationToken = default);
}