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
}
