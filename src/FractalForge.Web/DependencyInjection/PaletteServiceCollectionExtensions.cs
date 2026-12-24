using FractalForge.Core.Coloring;
using FractalForge.Core.Configuration;
using FractalForge.Core.Rendering;

namespace FractalForge.Web.DependencyInjection;

public static class PaletteServiceCollectionExtensions
{
    public static IServiceCollection AddFractalPalettes(this IServiceCollection services)
    {
        services.AddSingleton<IPalette>(
            new GradientPalette(
                PaletteKind.Warm,
                new RgbColor(24, 11, 53),
                new RgbColor(135, 54, 91),
                new RgbColor(228, 90, 56),
                new RgbColor(255, 210, 122)));

        services.AddSingleton<IPalette>(
            new GradientPalette(
                PaletteKind.Cold,
                new RgbColor(7, 22, 57),
                new RgbColor(24, 91, 145),
                new RgbColor(65, 190, 205),
                new RgbColor(220, 245, 255)));

        services.AddSingleton<IPalette>(
            new GradientPalette(
                PaletteKind.Neon,
                new RgbColor(18, 0, 47),
                new RgbColor(112, 0, 190),
                new RgbColor(0, 210, 255),
                new RgbColor(0, 255, 145),
                new RgbColor(255, 55, 125)));

        services.AddSingleton<IPalette>(
            new GradientPalette(
                PaletteKind.Pastel,
                new RgbColor(83, 75, 135),
                new RgbColor(162, 151, 196),
                new RgbColor(224, 179, 197),
                new RgbColor(248, 218, 180),
                new RgbColor(193, 225, 210)));

        services.AddSingleton<IPalette>(
            new GradientPalette(
                PaletteKind.Mono,
                new RgbColor(5, 5, 10),
                new RgbColor(65, 65, 72),
                new RgbColor(155, 155, 165),
                new RgbColor(255, 255, 255)));

        services.AddSingleton<IPaletteRegistry, PaletteRegistry>();

        services.AddSingleton<FractalRenderer>();

        return services;
    }
}
