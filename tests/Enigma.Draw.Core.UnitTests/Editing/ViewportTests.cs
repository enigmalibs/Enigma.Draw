using System.Collections.Generic;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class ViewportTests
{
    private static Viewport Sized(double width = 800, double height = 600) => new() { Size = new Size2D(width, height) };

    private static void Near(Point2D expected, Point2D actual)
    {
        Assert.Equal(expected.X, actual.X, 9);
        Assert.Equal(expected.Y, actual.Y, 9);
    }

    [Fact]
    public void ToWorldAndToScreen_AreInverses()
    {
        Viewport viewport = Sized();
        viewport.ZoomAt(new Point2D(100, 50), 2.5);
        viewport.PanBy(37, -12);

        Point2D screen = new(321, 123);

        Near(screen, viewport.ToScreen(viewport.ToWorld(screen)));
        Near(screen, viewport.WorldToScreen.Transform(viewport.ToWorld(screen)));
    }

    [Fact]
    public void ZoomAt_KeepsTheWorldPointUnderTheAnchor()
    {
        Viewport viewport = Sized();
        viewport.PanBy(-100, -40);
        Point2D anchor = new(250, 175);
        Point2D before = viewport.ToWorld(anchor);

        viewport.ZoomAt(anchor, 3);

        Assert.Equal(3, viewport.Zoom);
        Near(before, viewport.ToWorld(anchor));
    }

    [Theory]
    [InlineData(100, Viewport.MaxZoom)]
    [InlineData(0.001, Viewport.MinZoom)]
    public void ZoomAt_ClampsAtBothEnds(double zoom, double expected)
    {
        Viewport viewport = Sized();

        viewport.ZoomAt(default, zoom);

        Assert.Equal(expected, viewport.Zoom);
    }

    [Fact]
    public void ZoomInAndOut_StepAboutTheCentre_AndComeBackTo100()
    {
        Viewport viewport = Sized();
        Point2D centre = viewport.ToWorld(new Point2D(400, 300));

        viewport.ZoomIn();
        Assert.Equal(1.25, viewport.Zoom);
        Near(centre, viewport.ToWorld(new Point2D(400, 300)));

        viewport.ZoomOut();
        Assert.Equal(1, viewport.Zoom);
    }

    [Fact]
    public void PanBy_MovesTheContentWithThePointer()
    {
        Viewport viewport = Sized();
        viewport.ZoomAt(default, 2);

        viewport.PanBy(20, 10);

        // Dragging right and down by (20, 10) pixels at 200 % moves the view up and left by (10, 5) units.
        Near(new Point2D(-10, -5), viewport.Pan);
    }

    [Fact]
    public void GoToOrigin_PutsTheOriginTopLeft_AndKeepsTheZoom()
    {
        Viewport viewport = Sized();
        viewport.ZoomAt(new Point2D(300, 300), 2);
        viewport.PanBy(55, 66);

        viewport.GoToOrigin();

        Assert.Equal(default, viewport.Pan);
        Assert.Equal(2, viewport.Zoom);
    }

    [Fact]
    public void ResetZoom_Returns100AboutTheCentre()
    {
        Viewport viewport = Sized();
        viewport.ZoomAt(new Point2D(10, 10), 4);
        Point2D centre = viewport.ToWorld(new Point2D(400, 300));

        viewport.ResetZoom();

        Assert.Equal(1, viewport.Zoom);
        Near(centre, viewport.ToWorld(new Point2D(400, 300)));
    }

    [Fact]
    public void ZoomToFit_CentresTheContent()
    {
        Viewport viewport = Sized();
        Rect2D content = new(1000, 1000, 1440, 1040);

        viewport.ZoomToFit(content);

        // (800 − 80) / 1440 = 0.5 is the tighter of the two.
        Assert.Equal(0.5, viewport.Zoom, 9);
        Near(content.Center, viewport.ToWorld(new Point2D(400, 300)));
    }

    [Fact]
    public void ZoomToFit_NeverExceeds100()
    {
        Viewport viewport = Sized();

        viewport.ZoomToFit(new Rect2D(10, 10, 50, 20));

        Assert.Equal(1, viewport.Zoom);
        Near(new Point2D(35, 20), viewport.ToWorld(new Point2D(400, 300)));
    }

    [Fact]
    public void ZoomToFit_IsANoOpWithoutASize()
    {
        Viewport viewport = new();

        viewport.ZoomToFit(new Rect2D(0, 0, 5000, 5000));

        Assert.Equal(1, viewport.Zoom);
        Assert.Equal(default, viewport.Pan);
    }

    [Fact]
    public void VisibleWorld_IsTheScreenInWorldUnits()
    {
        Viewport viewport = Sized();
        viewport.ZoomAt(default, 2);
        viewport.PanBy(-200, -100);

        Assert.Equal(new Rect2D(100, 50, 400, 300), viewport.VisibleWorld);
    }

    [Fact]
    public void Changed_IsRaisedOnlyForRealChanges()
    {
        Viewport viewport = Sized();
        List<string> events = [];
        viewport.Changed += (_, _) => events.Add("changed");

        viewport.PanBy(0, 0);
        viewport.GoToOrigin();
        viewport.Size = new Size2D(800, 600);
        Assert.Empty(events);

        viewport.PanBy(1, 0);
        viewport.Size = new Size2D(640, 480);
        Assert.Equal(2, events.Count);
    }
}
