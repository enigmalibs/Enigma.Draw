using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class InteractionControllerHandleTests
{
    // a: 120 × 60 at (100, 100); its bottom-right handle at (220, 160), its rotate handle at (160, 76).
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "a", X = 100, Y = 100 },
                new GeometricShape { Id = "b", X = 400, Y = 100 },
                new GeometricShape { Id = "p", X = 100, Y = 300, Pinned = true },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    public InteractionControllerHandleTests() => _session.Viewport.Size = new Size2D(800, 600);

    private InteractionController Controller => _session.Interaction;

    private DiagramEditor Editor => _session.Editor;

    private Shape A => Editor.Document.Shapes[0];

    private void Drag(Point2D from, Point2D to, InputModifiers modifiers = InputModifiers.None)
    {
        Controller.OnPointerPressed(new PointerInput(from, PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput((from + to) / 2, PointerButton.None, modifiers));
        Controller.OnPointerMoved(new PointerInput(to, PointerButton.None, modifiers));
        Controller.OnPointerReleased(new PointerInput(to, PointerButton.Left, modifiers));
    }

    [Fact]
    public void ResizingByAHandle_IsOneUndoStep()
    {
        Editor.Select(["a"]);

        Drag(new Point2D(220, 160), new Point2D(260, 200));

        Assert.Equal(new Rect2D(100, 100, 160, 100), A.Bounds);
        Editor.Undo();
        Assert.Equal(new Rect2D(100, 100, 120, 60), A.Bounds);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void AGrabOffTheHandlesCentre_KeepsTheOffset()
    {
        Editor.Select(["a"]);

        // Grabbed 3 px left of the handle; the handle lands 3 px right of the release.
        Drag(new Point2D(217, 160), new Point2D(257, 160));

        Assert.Equal(160, A.Width);
    }

    [Fact]
    public void RotatingWithShift_LandsOnAMultipleOf15()
    {
        Editor.Select(["a"]);

        // From straight up to 36.9° clockwise of up (atan2(33, 44)), around the centre (160, 130).
        Drag(new Point2D(160, 76), new Point2D(193, 86), InputModifiers.Shift);

        Assert.Equal(0, A.Rotation % 15);
        Assert.Equal(30, A.Rotation);
        Editor.Undo();
        Assert.Equal(0, A.Rotation);
    }

    [Fact]
    public void RotatingFreely_RoundsToWholeDegrees()
    {
        Editor.Select(["a"]);

        Drag(new Point2D(160, 76), new Point2D(193, 86));

        Assert.Equal(37, A.Rotation);
    }

    [Fact]
    public void ADoubleClickOnTheRotateHandle_ResetsTheRotation()
    {
        Editor.Apply(document => DocumentEdits.ReplaceShape(document, document.Shapes[0] with { Rotation = 90 }));
        Editor.Select(["a"]);
        Point2D rotateHandle = Controller.Handles[^1].Screen;

        Controller.OnPointerPressed(new PointerInput(rotateHandle, PointerButton.Left, ClickCount: 1));
        Controller.OnPointerReleased(new PointerInput(rotateHandle, PointerButton.Left));
        Controller.OnPointerPressed(new PointerInput(rotateHandle, PointerButton.Left, ClickCount: 2));
        Controller.OnPointerReleased(new PointerInput(rotateHandle, PointerButton.Left));

        Assert.Equal(0, A.Rotation);
        Editor.Undo();
        Assert.Equal(90, A.Rotation);
    }

    [Fact]
    public void Cancel_RestoresAResize()
    {
        Editor.Select(["a"]);
        Controller.OnPointerPressed(new PointerInput(new Point2D(220, 160), PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput(new Point2D(300, 300)));

        Controller.Cancel();

        Assert.Equal(120, A.Width);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void NoHandles_ForTwoShapesOrAPinnedOne()
    {
        Editor.Select(["a", "b"]);
        Assert.Empty(Controller.Handles);

        Editor.Select(["p"]);
        Assert.Empty(Controller.Handles);

        Editor.Select(["a"]);
        Assert.Equal(9, Controller.Handles.Count);
    }

    [Fact]
    public void TheCursor_FollowsTheHandleUnderThePointer()
    {
        Editor.Select(["a"]);

        Controller.OnPointerMoved(new PointerInput(new Point2D(220, 160)));
        Assert.Equal(CursorKind.SizeNWSE, Controller.Cursor);

        Controller.OnPointerMoved(new PointerInput(new Point2D(220, 100)));
        Assert.Equal(CursorKind.SizeNESW, Controller.Cursor);

        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 100)));
        Assert.Equal(CursorKind.SizeNS, Controller.Cursor);

        Controller.OnPointerMoved(new PointerInput(new Point2D(100, 130)));
        Assert.Equal(CursorKind.SizeWE, Controller.Cursor);

        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 76)));
        Assert.Equal(CursorKind.Cross, Controller.Cursor);
    }
}
