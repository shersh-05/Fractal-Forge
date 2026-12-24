using FractalForge.Core.Geometry;
using FractalForge.Core.Variations;

namespace FractalForge.Core.Configuration;

public sealed record GenerationOptions
{
    public int Width { get; init; } = 1920;
    public int Height { get; init; } = 1080;
    public int Parallelism { get; init; } = 1;
    public long Seed { get; init; } = 5;
    public long Iterations { get; init; } = 2500;
    public PaletteKind Palette { get; init; } = PaletteKind.Warm;
   
    public AffineTransform AffineTransform { get; init; } =
        new(A: 0.65, B: 0.0, C: 0.5, D: 0.0, E: 0.65, F: 0.5);
    
    public IReadOnlyList<WeightedVariation> Variations { get; init; } = 
        Array.AsReadOnly( 
        [
            new WeightedVariation(VariationKind.Swirl, 1.0),
            new WeightedVariation(VariationKind.Horseshoe, 0.8)
        ]);

}