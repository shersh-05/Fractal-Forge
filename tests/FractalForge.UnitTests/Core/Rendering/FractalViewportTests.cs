using FractalForge.Core.Geometry;
using FractalForge.Core.Rendering;
using Xunit;

namespace FractalForge.UnitTests.Core.Rendering;

public sealed class FractalViewportTests
{
    private const double Precision = 1e-12;

    [Fact]
    public void CreateDefault_CreatesViewportCenteredAtOrigin()
    {
        // Act
        var viewport = FractalViewport.CreateDefault(1920, 1080);

        // Assert
        Assert.Equal(1920, viewport.Width);
        Assert.Equal(1080, viewport.Height);

        Assert.Equal(-2.0, viewport.MinY);
        Assert.Equal(2.0, viewport.MaxY);

        Assert.InRange(Math.Abs(viewport.MinX + 16.0 / 9.0 * 2.0), 0.0, Precision);
        Assert.InRange(Math.Abs(viewport.MaxX - 16.0 / 9.0 * 2.0), 0.0, Precision);
    }

    [Fact]
    public void Constructor_WideImage_ExpandsHorizontalBounds()
    {
        // Arrange & Act
        var viewport = new FractalViewport( 160, 90, -1.0, 1.0, -1.0, 1.0);

        // Assert
        Assert.Equal(-1.0, viewport.MinY);
        Assert.Equal(1.0, viewport.MaxY);

        var expectedHalfWidth = 160.0 / 90.0;

        Assert.InRange(Math.Abs(viewport.MinX + expectedHalfWidth), 0.0, Precision);
        Assert.InRange(Math.Abs(viewport.MaxX - expectedHalfWidth), 0.0, Precision);
    }

    [Fact]
    public void Constructor_TallImage_ExpandsVerticalBounds()
    {
        // Arrange & Act
        var viewport = new FractalViewport(90, 160, -1.0, 1.0, -1.0, 1.0);

        // Assert
        Assert.Equal(-1.0, viewport.MinX);
        Assert.Equal(1.0, viewport.MaxX);

        var expectedHalfHeight = 160.0 / 90.0;

        Assert.InRange( Math.Abs(viewport.MinY + expectedHalfHeight), 0.0, Precision);
        Assert.InRange( Math.Abs(viewport.MaxY - expectedHalfHeight), 0.0, Precision);
    }

    [Fact]
    public void Constructor_PreservesAspectRatio()
    {
        // Arrange
        var viewport = new FractalViewport(1920, 1080, -1.0, 1.0, -1.0, 1.0);

        // Act
        var actualAspectRatio = viewport.WorldWidth / viewport.WorldHeight;

        var expectedAspectRatio = 1920.0 / 1080.0;

        // Assert
        Assert.InRange( Math.Abs(actualAspectRatio - expectedAspectRatio), 0.0, Precision);
    }

    [Fact]
    public void TryMap_Origin_MapsToImageCenter()
    {
        // Arrange
        var viewport = FractalViewport.CreateDefault(100, 50);

        // Act
        var success = viewport.TryMap(
            new Point2D(0.0, 0.0),
            out var pixelX,
            out var pixelY);

        // Assert
        Assert.True(success);
        Assert.Equal(50, pixelX);
        Assert.Equal(25, pixelY);
    }

    [Fact]
    public void TryMap_TopLeftBoundary_MapsToFirstPixel()
    {
        // Arrange
        var viewport = FractalViewport.CreateDefault(100, 50);

        // Act
        var success = viewport.TryMap(
            new Point2D(viewport.MinX, viewport.MaxY),
            out var pixelX,
            out var pixelY);

        // Assert
        Assert.True(success);
        Assert.Equal(0, pixelX);
        Assert.Equal(0, pixelY);
    }

    [Fact]
    public void TryMap_BottomRightBoundary_MapsToLastPixel()
    {
        // Arrange
        var viewport = FractalViewport.CreateDefault(100, 50);

        // Act
        var success = viewport.TryMap(
            new Point2D(viewport.MaxX, viewport.MinY),
            out var pixelX,
            out var pixelY);

        // Assert
        Assert.True(success);
        Assert.Equal(99, pixelX);
        Assert.Equal(49, pixelY);
    }

    [Theory]
    [InlineData(-5.0, 0.0)]
    [InlineData(5.0, 0.0)]
    [InlineData(0.0, -3.0)]
    [InlineData(0.0, 3.0)]
    public void TryMap_PointOutsideViewport_ReturnsFalse(double x, double y)
    {
        // Arrange
        var viewport = FractalViewport.CreateDefault(100, 50);

        // Act
        var success = viewport.TryMap(
            new Point2D(x, y),
            out var pixelX,
            out var pixelY);

        // Assert
        Assert.False(success);
        Assert.Equal(0, pixelX);
        Assert.Equal(0, pixelY);
    }

    [Fact]
    public void TryMap_NonFinitePoint_ReturnsFalse()
    {
        // Arrange
        var viewport = FractalViewport.CreateDefault(100, 50);

        // Act
        var success = viewport.TryMap(
            new Point2D(double.NaN, 0.0),
            out var pixelX,
            out var pixelY);

        // Assert
        Assert.False(success);
        Assert.Equal(0, pixelX);
        Assert.Equal(0, pixelY);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    [InlineData(-1, 100)]
    [InlineData(100, -1)]
    public void Constructor_InvalidDimensions_ThrowsException(int width, int height)
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => FractalViewport.CreateDefault(width, height));

    [Fact]
    public void Constructor_InvalidHorizontalBounds_ThrowsException()
        => Assert.Throws<ArgumentException>(
            () => new FractalViewport(
                100, 100,
                1.0, 1.0,
                -1.0, 1.0));

    [Fact]
    public void Constructor_InvalidVerticalBounds_ThrowsException()
        => Assert.Throws<ArgumentException>(
            () => new FractalViewport(
                100, 100,
                -1.0, 1.0,
                2.0, 1.0));

    [Fact]
    public void Constructor_NonFiniteBounds_ThrowsException()
        => Assert.Throws<ArgumentException>(
            () => new FractalViewport(
                100, 100,
                double.NaN, 1.0,
                -1.0, 1.0));
}
