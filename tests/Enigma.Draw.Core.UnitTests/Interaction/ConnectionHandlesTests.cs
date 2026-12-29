using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class ConnectionHandlesTests
{
    private static readonly GeometricShape Shape = new() { Id = "s", X = 100, Y = 100 };

    [Fact]
    public void Handles_StayFourteenPixelsOut_AtEveryZoom()
    {
        Viewport viewport = new() { Size = new Size2D(800, 600) };
        viewport.ZoomAt(new Point2D(0, 0), 2);

        Assert.Equal(new Point2D(440 + 14, 260), ConnectionHandles.For(Shape, viewport)[1].Screen);
    }

    [Fact]
    public void SnapSide_TakesTheAnchorWithinReach_ElseAuto()
    {
        Viewport viewport = new() { Size = new Size2D(800, 600) };

        Assert.Equal(AnchorSide.Bottom, ConnectionHandles.SnapSide(Shape, viewport, new Point2D(165, 152)));
        Assert.Equal(AnchorSide.Auto, ConnectionHandles.SnapSide(Shape, viewport, new Point2D(160, 130)));
    }

    [Fact]
    public void HandleAt_FindsTheNearestInReach()
    {
        Viewport viewport = new() { Size = new Size2D(800, 600) };

        Assert.Equal(AnchorSide.Left, ConnectionHandles.HandleAt(ConnectionHandles.For(Shape, viewport), new Point2D(90, 133)));
        Assert.Null(ConnectionHandles.HandleAt(ConnectionHandles.For(Shape, viewport), new Point2D(60, 130)));
    }

    [Fact]
    public void SideAt_IsThePointOfTheNearestSide_LevelWithThePointer()
    {
        Viewport viewport = new() { Size = new Size2D(800, 600) };

        Assert.Equal((AnchorSide.Top, 0.25), ConnectionHandles.SideAt(Shape, viewport, new Point2D(130, 95)));
        Assert.Equal((AnchorSide.Right, 0.8), ConnectionHandles.SideAt(Shape, viewport, new Point2D(214, 148)));
        Assert.Equal((AnchorSide.Bottom, 0.1), ConnectionHandles.SideAt(Shape, viewport, new Point2D(112, 171.9)));
    }

    [Fact]
    public void SideAt_SnapsToTheMiddle_AndIsNothingAwayFromEverySide()
    {
        Viewport viewport = new() { Size = new Size2D(800, 600) };

        Assert.Equal((AnchorSide.Left, (double?)null), ConnectionHandles.SideAt(Shape, viewport, new Point2D(97, 134)));
        Assert.Null(ConnectionHandles.SideAt(Shape, viewport, new Point2D(160, 130)));
        Assert.Null(ConnectionHandles.SideAt(Shape, viewport, new Point2D(160, 80)));
    }

    [Fact]
    public void SideAt_MeasuresOnScreen_AtEveryZoom()
    {
        Viewport viewport = new() { Size = new Size2D(800, 600) };
        viewport.ZoomAt(new Point2D(0, 0), 2);

        // The top runs from (200, 200) to (440, 200) on screen: 10 px above it holds, 14 px does not.
        Assert.Equal((AnchorSide.Top, 0.75), ConnectionHandles.SideAt(Shape, viewport, new Point2D(380, 190)));
        Assert.Null(ConnectionHandles.SideAt(Shape, viewport, new Point2D(380, 186)));
    }

    [Fact]
    public void SideAt_FollowsTheOutline_NotTheBox()
    {
        Viewport viewport = new() { Size = new Size2D(800, 600) };
        GeometricShape ellipse = Shape with { Kind = ShapeKind.Ellipse };

        // The box's top-left corner is far from the ellipse; its curve at a quarter is not.
        Assert.Null(ConnectionHandles.SideAt(ellipse, viewport, new Point2D(102, 102)));
        Assert.Equal(AnchorSide.Top, ConnectionHandles.SideAt(ellipse, viewport, new Point2D(130, 104))?.Side);
    }
}
