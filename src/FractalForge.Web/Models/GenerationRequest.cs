using FractalForge.Core.Configuration;
using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;

namespace FractalForge.Web.Models;

public sealed record GenerationRequest
{
    public int Width { get; init; } = 1920;
    public int Height { get; init; } = 1080;
    public int Parallelism { get; init; } = 1;
    public long Seed { get; init; } = 5;
    public long Iterations { get; init; } = 2500;
    public PaletteKind Palette { get; init; } = PaletteKind.Warm;
    public AffineTransform AffineTransform { get; init; } =
        new(A: 0.65, B: 0.0, C: 0.5, D: 0.0, E: 0.65, F: 0.5);
    public List<WeightedVariationRequest> Variations { get; init; } =
    [
        new(VariationKind.Swirl, 1.0),
        new(VariationKind.Horseshoe, 0.8)
    ];

    public GenerationOptions ToGenerationOptions()
    {
        return new GenerationOptions
        {
            Width = Width,
            Height = Height,
            Parallelism = Parallelism,
            Seed = Seed,
            Iterations = Iterations,
            Palette = Palette,
            AffineTransform = AffineTransform,
            Variations = [.. Variations.Select(variation => new WeightedVariation(variation.Kind, variation.Weight))]
        };
    }
}

public sealed record WeightedVariationRequest(VariationKind Kind, double Weight);