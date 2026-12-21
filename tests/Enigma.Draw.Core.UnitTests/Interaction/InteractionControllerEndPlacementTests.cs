using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

/// <summary>
/// Dragging a selected connector's end places it anywhere along a shape's side, where it stays.
/// </summary>
public sealed class InteractionControllerEndPlacementTests
{
    // a: (100, 100)–(220, 160); b: (400, 100)–(520, 160); c: (100, 300)–(220, 360), its top from
    // (100, 300) to (220, 300). The connector "ab" runs from a's right (220, 130) to b's left (400, 130).
    private static readonly Point2D TargetHandle = new(400, 130);

    private DiagramSession _session = SessionOf(Document());

    private InteractionController Controller => _session.Interaction;

    private DiagramEditor Editor => _session.Editor;

    private Connector Ab => Editor.Document.Connectors.Single(connector => connector.Id == "ab");

    private static DiagramDocument Document(double cRotation = 0) => DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", X = 100, Y = 100 },
            new GeometricShape { Id = "b", X = 400, Y = 100 },
            new GeometricShape { Id = "c", X = 100, Y = 300, Rotation = cRotation },
        ],
        Connectors = [new Connector { Id = "ab", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") }],
    };

    private static DiagramSession SessionOf(DiagramDocument document)
    {
        int next = 0;
        DiagramSession session = new(new DiagramEditor(document, () => $"n{++next}"), ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);
        session.Editor.Select(["ab"]);

        return session;
    }

    private void Drag(Point2D from, Point2D to)
    {
        Controller.OnPointerPressed(new PointerInput(from, PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput((from + to) / 2, PointerButton.None));
        Controller.OnPointerMoved(new PointerInput(to, PointerButton.None));
        Controller.OnPointerReleased(new PointerInput(to, PointerButton.Left));
    }

    [Fact]
    public void DroppingOnAQuarterOfASide_AttachesThere_AndTheEndFollowsTheShape()
    {
        Drag(TargetHandle, new Point2D(130, 300));

        Assert.Equal(ConnectorEnd.Attached("c", AnchorSide.Top, 0.25), Ab.Target);

        DiagramDocument moved = DocumentEdits.ReplaceShape(Editor.Document, (GeometricShape)Editor.Document.Shapes[2] with { X = 300, Y = 400, Width = 200 });
        Assert.True(ConnectorGeometry.TryRoute(Ab, moved, out ConnectorRoute route));
        Assert.Equal(new Point2D(350, 400), route.End);

        Editor.Undo();
        Assert.Equal(ConnectorEnd.Attached("b"), Ab.Target);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void WhileDragging_TheEndIsPreviewedUnderThePointer_AndTheShapeMarked()
    {
        Controller.OnPointerPressed(new PointerInput(TargetHandle, PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput(new Point2D(190, 292), PointerButton.None));

        Assert.Equal(ConnectorEnd.Attached("c", AnchorSide.Top, 0.75), Ab.Target);
        Assert.Equal("c", Controller.TargetShapeId);
        Assert.True(ConnectorGeometry.TryRoute(Ab, Editor.Document, out ConnectorRoute route));
        Assert.Equal(new Point2D(190, 300), route.End);
    }

    [Fact]
    public void NearTheMiddle_ItSnapsToTheSidesUsualAnchor()
    {
        Drag(TargetHandle, new Point2D(163, 302));

        Assert.Equal(ConnectorEnd.Attached("c", AnchorSide.Top), Ab.Target);
    }

    [Fact]
    public void DeepInsideTheShape_ItTakesTheAutomaticSide()
    {
        Drag(TargetHandle, new Point2D(160, 330));

        Assert.Equal(ConnectorEnd.Attached("c"), Ab.Target);
    }

    [Fact]
    public void AwayFromEveryShape_ItIsFree()
    {
        Drag(TargetHandle, new Point2D(160, 280));

        Assert.Equal(ConnectorEnd.Free(new Point2D(160, 280)), Ab.Target);
    }

    [Fact]
    public void OnTheOtherEndsShape_NothingChanges()
    {
        Drag(TargetHandle, new Point2D(130, 102));

        Assert.Equal(ConnectorEnd.Attached("b"), Ab.Target);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void ZoomedIn_TheReachIsInScreenPixels()
    {
        _session.Viewport.ZoomAt(new Point2D(0, 0), 2);

        // c's top runs from (200, 600) to (440, 600) on screen; b's left anchor is at (800, 260).
        Drag(new Point2D(800, 260), new Point2D(260, 590));
        Assert.Equal(ConnectorEnd.Attached("c", AnchorSide.Top, 0.25), Ab.Target);

        Editor.Select(["ab"]);
        Point2D end = _session.Viewport.ToScreen(new Point2D(130, 300));
        Drag(end, new Point2D(260, 575));
        Assert.Equal(ConnectorEnd.Free(new Point2D(130, 287.5)), Ab.Target);
    }

    [Fact]
    public void OnARotatedShape_ThePositionIsAlongItsOwnSide()
    {
        _session = SessionOf(Document(cRotation: 90));

        // Turned a quarter clockwise about (160, 330): its top now runs down the right, at x = 190,
        // from (190, 270) to (190, 390).
        Drag(TargetHandle, new Point2D(195, 300));

        Assert.Equal(ConnectorEnd.Attached("c", AnchorSide.Top, 0.25), Ab.Target);
        Assert.True(ConnectorGeometry.TryRoute(Ab, Editor.Document, out ConnectorRoute route));
        Assert.Equal(190, route.End.X, 9);
        Assert.Equal(300, route.End.Y, 9);
    }

    [Fact]
    public void DrawingAConnector_StillSnapsToTheFourAnchorsOnly()
    {
        Editor.Select([]);

        // From a's bottom connection handle (160, 174) to a quarter of c's top.
        Drag(new Point2D(160, 174), new Point2D(130, 302));

        Connector added = Editor.Document.Connectors[^1];
        Assert.NotEqual("ab", added.Id);
        Assert.Equal(ConnectorEnd.Attached("c"), added.Target);
    }
}
