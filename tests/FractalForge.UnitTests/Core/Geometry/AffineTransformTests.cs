using FractalForge.Core.Geometry;
using Xunit;

namespace FractalForge.UnitTests.Core.Geometry;

public sealed class AffineTransformTests
{
    [Fact]
    public void TryApply_ValidPoint_ReturnsTransformedPoint()
    {
        // Arrange
        var transform = new AffineTransform(
            A: 2,
            B: 3,
            C: 4,
            D: 5,
            E: 6,
            F: 7);

        var point = new Point2D(1, 2);

        // Act
        var success = transform.TryApply(point, out var result);

        // Assert
        Assert.True(success);
        Assert.Equal(new Point2D(12, 24), result);
    }

    [Fact]
    public void TryApply_NonFiniteResult_ReturnsFalse()
    {
        // Arrange
        var transform = new AffineTransform(
            A: double.MaxValue,
            B: 0,
            C: 0,
            D: 0,
            E: 1,
            F: 0);

        var point = new Point2D(2, 1);

        // Act
        var success = transform.TryApply(point, out var result);

        // Assert
        Assert.False(success);
        Assert.Equal(default, result);
    }

    [Fact]
    public void IsFinite_NonFiniteParameter_ReturnsFalse()
    {
        // Arrange
        var transform = new AffineTransform(
            A: double.NaN,
            B: 0,
            C: 0,
            D: 0,
            E: 1,
            F: 0);

        // Assert
        Assert.False(transform.IsFinite);
    }
}