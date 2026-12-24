using FractalForge.Core.Variations;

namespace FractalForge.Core.Configuration;

public readonly record struct WeightedVariation(
    VariationKind Kind,
    double Weight);