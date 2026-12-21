using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class InteractionControllerPlacementTests
{
    // One shape a at (0,0)–(120,60), at 100 % on an 800 × 600 viewport.
    private static readonly GeometricShape Ellipse = (GeometricShape)ShapeCatalog.Find("ellipse")!.Prototype;

    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a" }] }, () => "n1"),
        ApproximateTextMeasurer.Instance);

    private readonly List<TextEditTarget> _edits = [];
    private readonly List<ContextTarget> _menus = [];
    private int _toolChanges;

    public InteractionControllerPlacementTests()
    {
        _session.Viewport.Size = new Size2D(800, 600);
        Controller.TextEditRequested += (_, target) => _edits.Add(target);
        Controller.ContextRequested += (_, target) => _menus.Add(target);
        Controller.ToolChanged += (_, _) => _toolChanges++;
    }

    private InteractionController Controller => _session.Interaction;

    private DiagramEditor Editor => _session.Editor;

    private void Press(double x, double y, PointerButton button = PointerButton.Left)
        => Controller.OnPointerPressed(new PointerInput(new Point2D(x, y), button));

    private void Move(double x, double y) => Controller.OnPointerMoved(new PointerInput(new Point2D(x, y)));

    private void Release(double x, double y, PointerButton button = PointerButton.Left)
        => Controller.OnPointerReleased(new PointerInput(new Point2D(x, y), button));

    [Fact]
    public void Arming_AddsNothing_AndShowsNoGhostUntilThePointerIsOverTheCanvas()
    {
        Controller.BeginPlacement(Ellipse);

        Assert.Same(Ellipse, Controller.PlacementPrototype);
        Assert.True(Controller.IsToolArmed);
        Assert.Null(Controller.PlacementGhost);
        Assert.Single(Editor.Document.Shapes);
        Assert.Equal(1, _toolChanges);
    }

    [Fact]
    public void TheGhost_FollowsThePointer_CentredOnIt()
    {
        Controller.BeginPlacement(Ellipse);

        Move(300, 200);
        Assert.Equal(new Point2D(300, 200), Controller.PlacementGhost!.Center);

        Move(500, 400);
        Assert.Equal(new Point2D(500, 400), Controller.PlacementGhost!.Center);
        Assert.Equal(CursorKind.Cross, Controller.Cursor);
    }

    [Fact]
    public void AClick_PlacesTheShapeCentredThere_Selected_AsOneUndoStep_AndEndsTheMode()
    {
        Controller.BeginPlacement(Ellipse);
        Move(300, 200);

        Press(300, 200);
        Release(300, 200);

        Shape placed = Editor.Document.Shapes[^1];
        Assert.Equal("n1", placed.Id);
        Assert.Equal(ShapeKind.Ellipse, Assert.IsType<GeometricShape>(placed).Kind);
        Assert.Equal(new Point2D(300, 200), placed.Center);
        Assert.Equal(["n1"], Editor.Selection);
        Assert.Null(Controller.PlacementPrototype);
        Assert.Null(Controller.PlacementGhost);
        Assert.Equal(2, _toolChanges);

        Editor.Undo();
        Assert.Single(Editor.Document.Shapes);
    }

    [Fact]
    public void AClickOnAShape_StillPlaces_InsteadOfSelecting()
    {
        Controller.BeginPlacement(Ellipse);

        Press(60, 30);

        Assert.Equal(2, Editor.Document.Shapes.Count);
        Assert.Equal(["n1"], Editor.Selection);
    }

    [Fact]
    public void PlacingAClassifier_OpensItsName()
    {
        Controller.BeginPlacement(ShapeCatalog.Find("uml-class")!.Prototype);

        Press(300, 200);

        Assert.Equal([new TextEditTarget("n1", TextEditPart.UmlName)], _edits);
    }

    [Fact]
    public void PlacingAShapeWithText_RequestsNoEdit()
    {
        Controller.BeginPlacement(Ellipse);

        Press(300, 200);

        Assert.Empty(_edits);
    }

    [Fact]
    public void Escape_EndsTheMode_KeepingTheSelection()
    {
        Editor.Select(["a"]);
        Controller.BeginPlacement(Ellipse);

        Controller.Cancel();

        Assert.False(Controller.IsToolArmed);
        Assert.Equal(["a"], Editor.Selection);

        // A second Esc clears the selection, as before.
        Controller.Cancel();
        Assert.Empty(Editor.Selection);
    }

    [Fact]
    public void ARightClick_EndsTheMode_AndOpensNoMenu()
    {
        Controller.BeginPlacement(Ellipse);

        Press(300, 200, PointerButton.Right);
        Release(300, 200, PointerButton.Right);

        Assert.False(Controller.IsToolArmed);
        Assert.Empty(_menus);
        Assert.Single(Editor.Document.Shapes);
    }

    [Fact]
    public void ArmingTheSameShapeAgain_EndsTheMode()
    {
        Controller.BeginPlacement(Ellipse);
        Controller.BeginPlacement(Ellipse);

        Assert.False(Controller.IsToolArmed);
        Assert.Equal(2, _toolChanges);
    }

    [Fact]
    public void ArmingAnotherShape_SwitchesTheGhost()
    {
        Shape rectangle = ShapeCatalog.Find("rectangle")!.Prototype;
        Controller.BeginPlacement(Ellipse);
        Controller.BeginPlacement(rectangle);

        Assert.Same(rectangle, Controller.PlacementPrototype);
    }

    [Fact]
    public void AMiddleDrag_PansWithoutEndingTheMode()
    {
        Controller.BeginPlacement(Ellipse);
        Move(300, 200);

        Press(300, 200, PointerButton.Middle);
        Move(350, 200);
        Release(350, 200, PointerButton.Middle);

        Assert.True(Controller.IsToolArmed);
        Assert.Equal(-50, _session.Viewport.Pan.X);
        Assert.Single(Editor.Document.Shapes);

        // The ghost stays under the pointer, in the panned world.
        Assert.Equal(_session.Viewport.ToWorld(new Point2D(350, 200)), Controller.PlacementGhost!.Center);
    }

    [Fact]
    public void LeavingTheCanvas_HidesTheGhost()
    {
        Controller.BeginPlacement(Ellipse);
        Move(300, 200);

        Controller.OnPointerExited();

        Assert.Null(Controller.PlacementGhost);
        Assert.True(Controller.IsToolArmed);
    }

    [Fact]
    public void WhilePlacing_NoConnectionHandleShows()
    {
        Move(60, 30);
        Assert.Equal("a", Controller.HoveredShapeId);
        Assert.NotEmpty(Controller.VisibleConnectionHandles);

        Controller.BeginPlacement(Ellipse);
        Move(60, 30);

        Assert.Empty(Controller.VisibleConnectionHandles);
    }

    [Fact]
    public void DuringAGesture_ArmingIsIgnored()
    {
        Press(400, 400);
        Move(450, 450);

        Controller.BeginPlacement(Ellipse);

        Assert.False(Controller.IsToolArmed);
    }

    [Fact]
    public void CancelTool_WithoutAMode_DoesNothing()
    {
        Controller.CancelTool();

        Assert.Equal(0, _toolChanges);
    }

    [Fact]
    public void TheClassifierGhost_HasTheSizeTheEditorWillGiveIt()
    {
        UmlClassifierShape prototype = (UmlClassifierShape)ShapeCatalog.Find("uml-class")!.Prototype;
        Controller.BeginPlacement(prototype);
        Move(300, 200);

        Shape ghost = Controller.PlacementGhost!;
        Press(300, 200);

        Shape placed = Editor.Document.Shapes.Single(shape => shape.Id == "n1");
        Assert.Equal(placed.Height, ghost.Height);
    }
}
