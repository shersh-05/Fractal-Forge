using FractalForge.Core.Generation;
using FractalForge.Core.Rendering;
using FractalForge.Infrastructure.Imaging;
using FractalForge.Infrastructure.Services;

namespace FractalForge.Web.DependencyInjection;

public static class FractalGenerationServiceCollectionExtensions
{
    public static IServiceCollection AddFractalGeneration(this IServiceCollection services)
    {
        services.AddFractalVariations();
        services.AddFractalPalettes();

        services.AddSingleton<IFractalGenerator, FractalGenerator>();
        services.AddSingleton<IPngEncoder, SkiaPngEncoder>();

        services.AddSingleton<FractalGenerationService>();

        return services;
    }
}