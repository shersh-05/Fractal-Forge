using FractalForge.Core.Configuration;
using FractalForge.Core.Validation;
using FractalForge.Core.Variations;
using Xunit;

namespace FractalForge.UnitTests.Core.Validation;

public sealed class GenerationOptionsValidatorTests
{
    [Fact]
    public void Validate_DefaultOptions_ReturnsNoErrors()
    {
        // Arrange
        var options = new GenerationOptions();

        // Act
        var errors = GenerationOptionsValidator.Validate(options);

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_InvalidDimensions_ReturnsErrors()
    {
        // Arrange
        var options = new GenerationOptions
        {
            Width = 0,
            Height = -100
        };

        // Act
        var errors = GenerationOptionsValidator.Validate(options);

        // Assert
        Assert.Contains("Image width must be greater than zero.", errors);
        Assert.Contains("Image height must be greater than zero.", errors);
    }

    [Fact]
    public void Validate_InvalidWeights_ReturnsErrors()
    {
        // Arrange
        var options = new GenerationOptions
        {
            Variations =
            [
                new WeightedVariation(VariationKind.Swirl, 0),
                new WeightedVariation(VariationKind.Linear, -1),
                new WeightedVariation(VariationKind.Heart, double.NaN)
            ]
        };

        // Act
        var errors = GenerationOptionsValidator.Validate(options);

        // Assert
        Assert.Equal(3, errors.Count);
    }

    [Fact]
    public void Validate_EmptyVariations_ReturnsError()
    {
        // Arrange
        var options = new GenerationOptions { Variations = [] };

        // Act
        var errors = GenerationOptionsValidator.Validate(options);

        // Assert
        Assert.Contains("At least one fractal variation must be specified.", errors);
    }

    [Fact]
    public void Validate_DuplicateVariations_ReturnsError()
    {
        // Arrange
        var options = new GenerationOptions
        {
            Variations =
            [
                new WeightedVariation(VariationKind.Swirl, 1.0),
                new WeightedVariation(VariationKind.Swirl, 0.8)
            ]
        };

        // Act
        var errors = GenerationOptionsValidator.Validate(options);

        // Assert
        Assert.Contains("Variation Swirl is specified more than once.", errors);
    }
    
    
    [Fact]
    public void Validate_ResourceLimitsExceeded_ReturnsErrors()
    {
        // Arrange
        var options = new GenerationOptions
        {
            Width = 4097,
            Height = 2048,
            Iterations = 100_000_001,
            Parallelism = 5
        };

        // Act
        var errors = GenerationOptionsValidator.Validate(options);

        // Assert
        Assert.Contains( $"Image width must not exceed {GenerationOptionsValidator.MaxImageWidth} pixels.", errors);
        Assert.Contains( $"Image size must not exceed {GenerationOptionsValidator.MaxImagePixels} pixels.", errors);
        Assert.Contains( $"Iteration count must not exceed {GenerationOptionsValidator.MaxIterations}.", errors);
        Assert.Contains( $"Parallelism must not exceed {GenerationOptionsValidator.MaxParallelism}.", errors);
    }

    [Fact]
    public void Validate_TooManyPixels_ReturnsError()
    {
        // Arrange
        var options = new GenerationOptions { Width = 2048, Height = 2048 };

        // Act
        var errors = GenerationOptionsValidator.Validate(options);

        // Assert
        Assert.Contains( $"Image size must not exceed {GenerationOptionsValidator.MaxImagePixels} pixels.", errors);
    }

}