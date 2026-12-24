using FractalForge.Core.Variations;

namespace FractalForge.Web.DependencyInjection;

public static class VariationServiceCollectionExtensions
{
    public static IServiceCollection AddFractalVariations(this IServiceCollection services)
    {
        services.AddSingleton<IFractalVariation, LinearVariation>();
        services.AddSingleton<IFractalVariation, SinusoidalVariation>();

        services.AddSingleton<IVariationRegistry, VariationRegistry>();

        return services;
    }
}