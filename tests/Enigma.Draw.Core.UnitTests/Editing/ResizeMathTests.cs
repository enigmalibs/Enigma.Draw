using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class ResizeMathTests
{
    // 100 × 50 at (100, 100): right edge 200, bottom edge 150.
    private static readonly GeometricShape Box = new() { Id = "a", X = 100, Y = 100, Width = 100, Height = 50 };

    [Theory]
    [InlineData(HandleKind.TopLeft, 90, 80, 90, 80, 110, 70)]
    [InlineData(HandleKind.Top, 999, 80, 100, 80, 100, 70)]
    [InlineData(HandleKind.TopRight, 220, 80, 100, 80, 120, 70)]
    [InlineData(HandleKind.Right, 220, 999, 100, 100, 120, 50)]
    [InlineData(HandleKind.BottomRight, 220, 170, 100, 100, 120, 70)]
    [InlineData(HandleKind.Bottom, -5, 170, 100, 100, 100, 70)]
    [InlineData(HandleKind.BottomLeft, 90, 170, 90, 100, 110, 70)]
    [InlineData(HandleKind.Left, 90, -5, 90, 100, 110, 50)]
    public void EachHandle_MovesItsSides_AndKeepsTheOpposite(HandleKind handle, double px, double py, double x, double y, double w, double h)
        => Assert.Equal(new Rect2D(x, y, w, h), ResizeMath.Resize(Box, handle, new Point2D(px, py), keepAspect: false));

    [Fact]
    public void NoSide_GoesBelowTheMinimum_AndTheBoxNeverFlips()
    {
        Rect2D squashed = ResizeMath.Resize(Box, HandleKind.BottomRight, new Point2D(0, 0), keepAspect: false);

        Assert.Equal(new Rect2D(100, 100, Shape.MinSize, Shape.MinSize), squashed);

        Rect2D pastLeft = ResizeMath.Resize(Box, HandleKind.Left, new Point2D(500, 0), keepAspect: false);
        Assert.Equal(new Rect2D(200 - Shape.MinSize, 100, Shape.MinSize, 50), pastLeft);
    }

    [Theory]
    [InlineData(90)]
    [InlineData(30)]
    public void OnARotatedShape_TheOppositeCornerKeepsItsWorldPosition(double rotation)
    {
        GeometricShape shape = Box with { Rotation = rotation };
        Point2D topLeftBefore = ShapeBounds.WorldCorners(shape)[0];
        Point2D pointer = ShapeBounds.LocalToWorld(shape).Transform(new Point2D(130, 80));

        Rect2D bounds = ResizeMath.Resize(shape, HandleKind.BottomRight, pointer, keepAspect: false);
        GeometricShape resized = shape with { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height };

        Assert.Equal(130, bounds.Width, 2);
        Assert.Equal(80, bounds.Height, 2);
        Point2D topLeftAfter = ShapeBounds.WorldCorners(resized)[0];
        Assert.Equal(topLeftBefore.X, topLeftAfter.X, 1);
        Assert.Equal(topLeftBefore.Y, topLeftAfter.Y, 1);
    }

    [Fact]
    public void KeepAspect_AppliesTheLargerScaleToBothSides()
    {
        // Pulled to 150 × 60: 1.5 wide, 1.2 tall; the larger wins.
        Rect2D bounds = ResizeMath.Resize(Box, HandleKind.BottomRight, new Point2D(250, 160), keepAspect: true);

        Assert.Equal(new Rect2D(100, 100, 150, 75), bounds);
    }

    [Fact]
    public void KeepAspect_IsIgnoredOnAnEdge()
        => Assert.Equal(
            new Rect2D(100, 100, 150, 50),
            ResizeMath.Resize(Box, HandleKind.Right, new Point2D(250, 0), keepAspect: true));
}
