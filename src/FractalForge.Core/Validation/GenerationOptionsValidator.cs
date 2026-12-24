using FractalForge.Core.Configuration;
using FractalForge.Core.Variations;

namespace FractalForge.Core.Validation;

public static class GenerationOptionsValidator
{
    public static IReadOnlyList<string> Validate(GenerationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();

        if (options.Width <= 0) errors.Add("Image width must be greater than zero.");
        if (options.Height <= 0) errors.Add("Image height must be greater than zero.");
        if (options.Iterations <= 0) errors.Add("Iteration count must be greater than zero.");
        if (options.Parallelism <= 0) errors.Add("Parallelism must be greater than zero.");
        if (!options.AffineTransform.IsFinite) errors.Add("All affine transformation parameters must be finite.");
        if (!Enum.IsDefined(options.Palette)) errors.Add("Unknown color palette.");
        
        if (options.Variations.Count == 0)
            errors.Add("At least one fractal variation must be specified.");
        else
        {
            var totalWeight = 0.0;
            var registeredKinds = new HashSet<VariationKind>();

            foreach (var variation in options.Variations)
            {
                if (!Enum.IsDefined(variation.Kind))
                    errors.Add($"Unknown variation: {variation.Kind}.");

                if (!registeredKinds.Add(variation.Kind))
                    errors.Add($"Variation {variation.Kind} is specified more than once.");

                if (!double.IsFinite(variation.Weight) || variation.Weight <= 0)
                {
                    errors.Add($"Weight for variation {variation.Kind} must be a positive finite number.");
                    continue;
                }

                totalWeight += variation.Weight;

                if (double.IsFinite(totalWeight)) continue;
                
                errors.Add("Total variation weight must be finite.");
                break;
            }
        }

        return errors.AsReadOnly();
    }
}
