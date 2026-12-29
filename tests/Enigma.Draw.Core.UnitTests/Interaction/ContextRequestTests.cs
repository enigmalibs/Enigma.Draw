using System.Collections.Generic;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class ContextRequestTests
{
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a", X = 100, Y = 100 }] }),
        ApproximateTextMeasurer.Instance);

    private readonly List<ContextTarget> _requests = [];

    public ContextRequestTests()
    {
        _session.Viewport.Size = new Size2D(800, 600);
        _session.Interaction.ContextRequested += (_, target) => _requests.Add(target);
    }

    private void RightClick(double x, double y, double releaseX, double releaseY)
    {
        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(x, y), PointerButton.Right));
        _session.Interaction.OnPointerMoved(new PointerInput(new Point2D(releaseX, releaseY)));
        _session.Interaction.OnPointerReleased(new PointerInput(new Point2D(releaseX, releaseY), PointerButton.Right));
    }

    [Fact]
    public void ARightClickOnAShape_SelectsIt_AndAsksForTheShapeMenu()
    {
        RightClick(150, 120, 151, 121);

        ContextTarget target = Assert.Single(_requests);
        Assert.Equal(ContextTargetKind.Shape, target.Kind);
        Assert.Equal("a", target.ElementId);
        Assert.Equal(["a"], _session.Editor.Selection);
        Assert.Equal(new Point2D(151, 121), _session.Interaction.LastContextPoint);
    }

    [Fact]
    public void ARightClickOnEmptyCanvas_AsksForTheCanvasMenu()
    {
        RightClick(500, 400, 500, 400);

        ContextTarget target = Assert.Single(_requests);
        Assert.Equal(ContextTargetKind.Canvas, target.Kind);
        Assert.Null(target.ElementId);
        Assert.Equal(new Point2D(500, 400), target.World);
    }

    [Fact]
    public void ARightDrag_AsksForNothing()
    {
        RightClick(500, 400, 520, 400);

        Assert.Empty(_requests);
    }

    [Fact]
    public void TheKeyboard_AsksAtTheFirstSelectedShape_ElseAtTheMiddleOfTheView()
    {
        _session.Interaction.RequestContextMenu();
        Assert.Equal(new ContextTarget(ContextTargetKind.Canvas, null, new Point2D(400, 300)), _requests[^1]);

        _session.Editor.Select(["a"]);
        _session.Interaction.RequestContextMenu();
        Assert.Equal(new ContextTarget(ContextTargetKind.Shape, "a", new Point2D(160, 130)), _requests[^1]);
    }
}
