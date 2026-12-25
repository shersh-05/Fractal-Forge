using FractalForge.Core.Configuration;
using FractalForge.Core.Variations;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FractalForge.Web.Pages;

public sealed class IndexModel : PageModel
{
    public IReadOnlyList<PaletteOption> Palettes { get; } =
    [
        .. Enum.GetValues<PaletteKind>()
            .Select(kind => new PaletteOption(
                kind,
                kind.ToString().ToLowerInvariant()))
    ];

    public IReadOnlyList<VariationOption> Variations { get; } =
    [
        .. Enum.GetValues<VariationKind>()
            .Select(kind => new VariationOption(
                kind,
                kind is VariationKind.Swirl or VariationKind.Horseshoe,
                GetDefaultWeight(kind)))
    ];

    public void OnGet()
    {
    }

    private static double GetDefaultWeight(VariationKind kind)
    {
        return kind switch
        {
            VariationKind.Swirl => 1.0,
            VariationKind.Horseshoe => 0.8,
            _ => 1.0
        };
    }

    public sealed record PaletteOption(PaletteKind Kind, string Name);
    public sealed record VariationOption(VariationKind Kind, bool Enabled, double DefaultWeight);
}