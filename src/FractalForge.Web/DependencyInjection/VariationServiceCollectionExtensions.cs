using FractalForge.Core.Variations;

namespace FractalForge.Web.DependencyInjection;

public static class VariationServiceCollectionExtensions
{
    public static IServiceCollection AddFractalVariations(this IServiceCollection services)
    {
        services.AddSingleton<IFractalVariation, LinearVariation>();
        services.AddSingleton<IFractalVariation, SinusoidalVariation>();
        services.AddSingleton<IFractalVariation, SphericalVariation>();
        services.AddSingleton<IFractalVariation, SwirlVariation>();
        services.AddSingleton<IFractalVariation, HorseshoeVariation>();
        services.AddSingleton<IFractalVariation, PolarVariation>();
        services.AddSingleton<IFractalVariation, HeartVariation>();
        services.AddSingleton<IFractalVariation, DiskVariation>();

        services.AddSingleton<IVariationRegistry, VariationRegistry>();

        return services;
    }
}