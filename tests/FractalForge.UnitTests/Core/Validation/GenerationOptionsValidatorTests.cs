using FractalForge.Core.Configuration;
using FractalForge.Core.Validation;
using Xunit;

namespace FractalForge.Tests.Core.Validation;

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
                new WeightedVariation(FractalForge.Core.Variations.VariationKind.Swirl, 0),
                new WeightedVariation(FractalForge.Core.Variations.VariationKind.Linear, -1),
                new WeightedVariation(FractalForge.Core.Variations.VariationKind.Heart, double.NaN)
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
}