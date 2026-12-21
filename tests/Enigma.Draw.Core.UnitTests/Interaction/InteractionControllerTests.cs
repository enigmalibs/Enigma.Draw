using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class InteractionControllerTests
{
    // Three shapes at 100 % on an 800 × 600 viewport: a at (0,0), b at (200,0), pinned p at (400,0); each 120 × 60.
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "a", X = 0, Y = 0 },
                new GeometricShape { Id = "b", X = 200, Y = 0 },
                new GeometricShape { Id = "p", X = 400, Y = 0, Pinned = true },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    public InteractionControllerTests() => _session.Viewport.Size = new Size2D(800, 600);

    private InteractionController Controller => _session.Interaction;

    private DiagramEditor Editor => _session.Editor;

    private Shape Shape(string id) => Editor.Document.Shapes.Single(shape => shape.Id == id);

    private void Press(double x, double y, PointerButton button = PointerButton.Left, InputModifiers modifiers = InputModifiers.None)
        => Controller.OnPointerPressed(new PointerInput(new Point2D(x, y), button, modifiers));

    private void Move(double x, double y, InputModifiers modifiers = InputModifiers.None)
        => Controller.OnPointerMoved(new PointerInput(new Point2D(x, y), PointerButton.None, modifiers));

    private void Release(double x, double y, PointerButton button = PointerButton.Left, InputModifiers modifiers = InputModifiers.None)
        => Controller.OnPointerReleased(new PointerInput(new Point2D(x, y), button, modifiers));

    private void Drag(double fromX, double fromY, double toX, double toY, InputModifiers modifiers = InputModifiers.None, PointerButton button = PointerButton.Left)
    {
        Press(fromX, fromY, button, modifiers);
        Move((fromX + toX) / 2, (fromY + toY) / 2, modifiers);
        Move(toX, toY, modifiers);
        Release(toX, toY, button, modifiers);
    }

    [Fact]
    public void AClick_SelectsTheShape()
    {
        Press(10, 10);
        Release(10, 10);

        Assert.Equal(["a"], Editor.Selection);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void AClickOnNothing_ClearsTheSelection()
    {
        Editor.Select(["a", "b"]);

        Press(10, 300);
        Release(10, 300);

        Assert.Empty(Editor.Selection);
    }

    [Fact]
    public void ShiftClick_Toggles()
    {
        Editor.Select(["a"]);

        Press(210, 10, modifiers: InputModifiers.Shift);
        Release(210, 10, modifiers: InputModifiers.Shift);
        Assert.Equal(["a", "b"], Editor.Selection.Order());

        Press(10, 10, modifiers: InputModifiers.Control);
        Release(10, 10, modifiers: InputModifiers.Control);
        Assert.Equal(["b"], Editor.Selection);
    }

    [Fact]
    public void ADrag_MovesTheShape_AsExactlyOneUndoStep()
    {
        Drag(10, 10, 60, 40);

        Assert.Equal(new Point2D(50, 30), new Point2D(Shape("a").X, Shape("a").Y));
        Editor.Undo();
        Assert.Equal(0, Shape("a").X);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void ATwoPixelDrag_MovesNothing()
    {
        Drag(10, 10, 12, 10);

        Assert.Equal(0, Shape("a").X);
        Assert.False(Editor.CanUndo);
        Assert.Equal(["a"], Editor.Selection);
    }

    [Fact]
    public void AHundredPixelDragAtZoom2_Moves50Units()
    {
        _session.Viewport.ZoomAt(default, 2);

        Drag(20, 20, 120, 20);

        Assert.Equal(50, Shape("a").X);
    }

    [Fact]
    public void Shift_ConstrainsTheMoveToItsDominantAxis()
    {
        // Shift at the press would toggle the shape; it is held from the first move on.
        Press(10, 10);
        Move(40, 20, InputModifiers.Shift);
        Move(70, 30, InputModifiers.Shift);
        Release(70, 30, modifiers: InputModifiers.Shift);

        Assert.Equal(60, Shape("a").X);
        Assert.Equal(0, Shape("a").Y);
    }

    [Fact]
    public void Escape_MidDrag_RestoresTheDocument()
    {
        Press(10, 10);
        Move(60, 60);
        Assert.Equal(50, Shape("a").X);

        Controller.Cancel();
        Release(60, 60);

        Assert.Equal(0, Shape("a").X);
        Assert.False(Editor.CanUndo);
        Assert.False(Editor.IsDirty);
    }

    [Fact]
    public void Escape_WhenIdle_ClearsTheSelection()
    {
        Editor.Select(["a"]);

        Controller.Cancel();

        Assert.Empty(Editor.Selection);
    }

    [Fact]
    public void DraggingOneOfSeveralSelected_MovesThemAll_ButNotThePinned()
    {
        Editor.Select(["a", "b", "p"]);

        Drag(210, 10, 230, 50);

        Assert.Equal(20, Shape("a").X);
        Assert.Equal(220, Shape("b").X);
        Assert.Equal(40, Shape("b").Y);
        Assert.Equal(400, Shape("p").X);
        Assert.Equal(3, Editor.Selection.Count);
    }

    [Fact]
    public void ARubberBand_SelectsTheShapesItTouches()
    {
        Drag(150, 100, 250, 30);

        Assert.Equal(["b"], Editor.Selection);
        Assert.Null(Controller.MarqueeScreen);
    }

    [Fact]
    public void ARubberBandWithShift_AddsToTheSelection()
    {
        Editor.Select(["a"]);

        Drag(380, 100, 450, 30, InputModifiers.Shift);

        Assert.Equal(["a", "p"], Editor.Selection.Order());
    }

    [Fact]
    public void TheRubberBand_IsExposedWhileDrawn()
    {
        Press(150, 100);
        Move(250, 30);

        Assert.Equal(new Rect2D(150, 30, 100, 70), Controller.MarqueeScreen);
    }

    [Fact]
    public void MiddleDrag_Pans_WithoutChangingTheDocument()
    {
        DiagramDocument before = Editor.Document;

        Drag(300, 300, 340, 320, button: PointerButton.Middle);

        Assert.Equal(new Point2D(-40, -20), _session.Viewport.Pan);
        Assert.Same(before, Editor.Document);
    }

    [Fact]
    public void SpaceDrag_Pans_EvenOverAShape()
    {
        DiagramDocument before = Editor.Document;
        Controller.IsPanKeyDown = true;
        Assert.Equal(CursorKind.Hand, Controller.Cursor);

        Drag(10, 10, 30, 10);

        Assert.Equal(new Point2D(-20, 0), _session.Viewport.Pan);
        Assert.Same(before, Editor.Document);
        Assert.Empty(Editor.Selection);
    }

    [Theory]
    [InlineData(InputModifiers.None, 1)]
    [InlineData(InputModifiers.Shift, 10)]
    [InlineData(InputModifiers.Control, 50)]
    public void Nudge_MovesByTheModifiersStep(InputModifiers modifiers, double step)
    {
        Editor.Select(["a"]);

        Controller.Nudge(NudgeDirection.Right, modifiers);
        Controller.Nudge(NudgeDirection.Down, modifiers);

        Assert.Equal(new Point2D(step, step), new Point2D(Shape("a").X, Shape("a").Y));
        Editor.Undo();
        Assert.Equal(new Point2D(step, 0), new Point2D(Shape("a").X, Shape("a").Y));
    }

    [Fact]
    public void RightPress_SelectsAnUnselectedShapeAlone()
    {
        Editor.Select(["b"]);

        Press(10, 10, PointerButton.Right);
        Release(10, 10, PointerButton.Right);

        Assert.Equal(["a"], Editor.Selection);
    }

    [Fact]
    public void RightPress_OnASelectedShapeOrOnNothing_ChangesNothing()
    {
        Editor.Select(["a", "b"]);

        Press(10, 10, PointerButton.Right);
        Press(10, 400, PointerButton.Right);

        Assert.Equal(2, Editor.Selection.Count);
    }

    [Fact]
    public void TheCursor_IsMoveOverASelectedUnpinnedShape()
    {
        Editor.Select(["a", "p"]);

        Move(10, 10);
        Assert.Equal(CursorKind.Move, Controller.Cursor);

        Move(410, 10);
        Assert.Equal(CursorKind.Arrow, Controller.Cursor);

        Move(210, 10);
        Assert.Equal(CursorKind.Arrow, Controller.Cursor);
    }
}
