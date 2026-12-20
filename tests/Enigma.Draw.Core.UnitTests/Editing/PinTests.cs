using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class PinTests
{
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "p", X = 100, Y = 100, Pinned = true },
                new GeometricShape { Id = "f", X = 400, Y = 100 },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    public PinTests() => _session.Viewport.Size = new Size2D(800, 600);

    private DiagramEditor Editor => _session.Editor;

    private Shape P => Editor.Document.Shapes.Single(shape => shape.Id == "p");

    [Fact]
    public void TogglePinned_PinsAllWhenAnyIsUnpinned_ThenUnpinsAll()
    {
        Editor.SelectAll();

        Assert.True(Editor.TogglePinned());
        Assert.All(Editor.Document.Shapes, shape => Assert.True(shape.Pinned));

        Assert.True(Editor.TogglePinned());
        Assert.All(Editor.Document.Shapes, shape => Assert.False(shape.Pinned));
    }

    [Fact]
    public void TogglePinned_WithoutShapes_DoesNothing()
        => Assert.False(Editor.TogglePinned());

    [Fact]
    public void APinnedShape_IgnoresMovesNudgesRotationsAndInspectorEdits()
    {
        Editor.Select(["p"]);

        Assert.False(Editor.MoveSelection(10, 10));
        Assert.False(_session.Interaction.Nudge(NudgeDirection.Right, InputModifiers.None));
        Assert.False(Editor.RotateSelection(90));
        Assert.False(Editor.UpdateShape("p", shape => shape with { Width = 300 }));
        Assert.False(Editor.SetCornerRadius(10));

        Assert.Equal(new Rect2D(100, 100, 120, 60), P.Bounds);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void APinnedShape_CannotBeDragged_OrResized()
    {
        Editor.Select(["p"]);
        Assert.Empty(_session.Interaction.Handles);

        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(150, 130), PointerButton.Left));
        _session.Interaction.OnPointerMoved(new PointerInput(new Point2D(250, 230)));
        _session.Interaction.OnPointerReleased(new PointerInput(new Point2D(250, 230), PointerButton.Left));

        Assert.Equal(new Point2D(100, 100), new Point2D(P.X, P.Y));
        Assert.False(Editor.CanUndo);
    }
}
