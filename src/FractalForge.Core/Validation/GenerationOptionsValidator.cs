
using FractalForge.Core.Configuration;
using FractalForge.Core.Variations;

namespace FractalForge.Core.Validation;

public static class GenerationOptionsValidator
{
    public const int MaxImageWidth = 4096;
    public const int MaxImageHeight = 4096;
    public const long MaxImagePixels = 3_145_728;
    public const long MaxIterations = 100_000_000;
    public const int MaxParallelism = 4;

    public static IReadOnlyList<string> Validate(GenerationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = new List<string>();

        if (options.Width <= 0)
            errors.Add("Image width must be greater than zero.");
        else if (options.Width > MaxImageWidth)
            errors.Add($"Image width must not exceed {MaxImageWidth} pixels.");

        if (options.Height <= 0)
            errors.Add("Image height must be greater than zero.");
        else if (options.Height > MaxImageHeight)
            errors.Add($"Image height must not exceed {MaxImageHeight} pixels.");

        if (options is { Width: > 0, Height: > 0 })
        {
            var pixelCount = (long)options.Width * options.Height;

            if (pixelCount > MaxImagePixels)
                errors.Add($"Image size must not exceed {MaxImagePixels} pixels.");
        }

        if (options.Iterations <= 0)
            errors.Add("Iteration count must be greater than zero.");
        else if (options.Iterations > MaxIterations)
            errors.Add($"Iteration count must not exceed {MaxIterations}.");

        if (options.Parallelism <= 0)
            errors.Add("Parallelism must be greater than zero.");
        else if (options.Parallelism > MaxParallelism)
            errors.Add($"Parallelism must not exceed {MaxParallelism}.");

        if (!options.AffineTransform.IsFinite)
            errors.Add("All affine transformation parameters must be finite.");


        if (!Enum.IsDefined(options.Palette))
            errors.Add("Unknown color palette.");

        if (options.Variations.Count == 0)
        {
            errors.Add("At least one fractal variation must be specified.");

            return errors.AsReadOnly();
        }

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

            if (!double.IsFinite(totalWeight))
            {
                errors.Add("Total variation weight must be finite.");
                break;
            }
        }

        return errors.AsReadOnly();
    }
}
