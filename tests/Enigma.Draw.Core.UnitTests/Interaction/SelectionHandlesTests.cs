using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class SelectionHandlesTests
{
    private static Viewport Viewport() => new() { Size = new Size2D(800, 600) };

    [Fact]
    public void AFreeShape_HasEightBoxHandlesAndARotateHandle()
    {
        var handles = SelectionHandles.For(new GeometricShape { Id = "a" }, Viewport());

        Assert.Equal(9, handles.Count);
        Assert.Equal(HandleKind.Rotate, handles[^1].Kind);
        Assert.Equal(ResizeMode.Free, ShapeCapabilities.GetResizeMode(new GeometricShape { Id = "a" }));
    }

    [Fact]
    public void TheHandles_SitOnTheBox_ThroughTheZoom()
    {
        Viewport viewport = Viewport();
        viewport.ZoomAt(default, 2);

        var handles = SelectionHandles.For(new GeometricShape { Id = "a", X = 10, Y = 20, Width = 100, Height = 50 }, viewport);

        Assert.Equal(new Point2D(20, 40), handles.Single(h => h.Kind == HandleKind.TopLeft).Screen);
        Assert.Equal(new Point2D(220, 140), handles.Single(h => h.Kind == HandleKind.BottomRight).Screen);
        Assert.Equal(new Point2D(120, 40 - SelectionHandles.RotateOffset), handles.Single(h => h.Kind == HandleKind.Rotate).Screen);
    }

    [Fact]
    public void UnderRotation_TheRotateHandle_FollowsTheShapesUp()
    {
        // Turned 90° clockwise about (50, 50): the top edge now faces right, its middle at (100, 50).
        var handles = SelectionHandles.For(new GeometricShape { Id = "a", X = 0, Y = 0, Width = 100, Height = 100, Rotation = 90 }, Viewport());

        Point2D rotate = handles.Single(h => h.Kind == HandleKind.Rotate).Screen;
        Assert.Equal(100 + SelectionHandles.RotateOffset, rotate.X, 9);
        Assert.Equal(50, rotate.Y, 9);
        Assert.Equal(new Point2D(100, 0), handles.Single(h => h.Kind == HandleKind.TopLeft).Screen);
    }

    [Fact]
    public void HandleAt_FindsTheNearestWithinTheRadius()
    {
        var handles = SelectionHandles.For(new GeometricShape { Id = "a", X = 0, Y = 0, Width = 120, Height = 60 }, Viewport());

        Assert.Equal(HandleKind.BottomRight, SelectionHandles.HandleAt(handles, new Point2D(124, 63)));
        Assert.Equal(HandleKind.Top, SelectionHandles.HandleAt(handles, new Point2D(60, 2)));
        Assert.Null(SelectionHandles.HandleAt(handles, new Point2D(30, 30)));
    }
}
