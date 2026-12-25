using FractalForge.Core.Configuration;
using FractalForge.Core.Generation;

namespace FractalForge.Infrastructure.Services;

public interface IFractalGenerationService
{
    byte[] Generate(
        GenerationOptions options,
        IProgress<GenerationProgress>? progress = null,
        CancellationToken cancellationToken = default);
}