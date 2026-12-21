using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class InteractionControllerConnectTests
{
    // a: (100, 100)–(220, 160), its right connection handle at (234, 130); b: (400, 100)–(520, 160),
    // its left anchor at (400, 130); c: (100, 300)–(220, 360). The connector "ab" runs from (220, 130)
    // to (400, 130); "free" from c's right side to the free point (400, 330).
    private static readonly Point2D ARightHandle = new(234, 130);

    private static readonly DiagramDocument Shapes = DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", X = 100, Y = 100 },
            new GeometricShape { Id = "b", X = 400, Y = 100 },
            new GeometricShape { Id = "c", X = 100, Y = 300 },
        ],
    };

    private DiagramSession _session;
    private int _next;

    public InteractionControllerConnectTests() => _session = SessionOf(Shapes);

    private DiagramSession SessionOf(DiagramDocument document)
    {
        DiagramSession session = new(new DiagramEditor(document, () => $"n{++_next}"), ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);

        return session;
    }

    private InteractionController Controller => _session.Interaction;

    private DiagramEditor Editor => _session.Editor;

    // A fresh session, so the connectors are no undo step.
    private void WithConnectors()
        => _session = SessionOf(Shapes with
        {
            Connectors =
            [
                new Connector { Id = "ab", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
                new Connector { Id = "free", Source = ConnectorEnd.Attached("c"), Target = ConnectorEnd.Free(new Point2D(400, 330)) },
            ],
        });

    private void Drag(Point2D from, Point2D to)
    {
        Controller.OnPointerPressed(new PointerInput(from, PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput((from + to) / 2, PointerButton.None));
        Controller.OnPointerMoved(new PointerInput(to, PointerButton.None));
        Controller.OnPointerReleased(new PointerInput(to, PointerButton.Left));
    }

    private void Click(Point2D at, InputModifiers modifiers = InputModifiers.None)
    {
        Controller.OnPointerPressed(new PointerInput(at, PointerButton.Left, modifiers));
        Controller.OnPointerReleased(new PointerInput(at, PointerButton.Left, modifiers));
    }

    [Fact]
    public void HoveringAShape_ShowsItsFourHandles_WhichStayWhileThePointerIsOnOne()
    {
        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 130), PointerButton.None));

        Assert.Equal("a", Controller.HoveredShapeId);
        Assert.Equal(
            [new ConnectionHandle(AnchorSide.Top, new Point2D(160, 86)), new ConnectionHandle(AnchorSide.Right, ARightHandle),
             new ConnectionHandle(AnchorSide.Bottom, new Point2D(160, 174)), new ConnectionHandle(AnchorSide.Left, new Point2D(86, 130))],
            Controller.VisibleConnectionHandles);

        Controller.OnPointerMoved(new PointerInput(ARightHandle, PointerButton.None));
        Assert.Equal("a", Controller.HoveredShapeId);
        Assert.Equal(CursorKind.Cross, Controller.Cursor);

        Controller.OnPointerMoved(new PointerInput(new Point2D(700, 500), PointerButton.None));
        Assert.Null(Controller.HoveredShapeId);
        Assert.Empty(Controller.VisibleConnectionHandles);

        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 130), PointerButton.None));
        Controller.OnPointerExited();
        Assert.Null(Controller.HoveredShapeId);
    }

    [Fact]
    public void DraggingFromAHandle_ToAnotherShape_AddsAnAttachedConnector_InOneUndoStep()
    {
        _session.ActiveConnectorKind = ConnectorKind.Inheritance;
        _session.ActiveRouting = ConnectorRouting.Straight;

        Drag(ARightHandle, new Point2D(403, 131));

        Connector added = Assert.Single(Editor.Document.Connectors);
        Assert.Equal(ConnectorKind.Inheritance, added.Kind);
        Assert.Equal(ConnectorRouting.Straight, added.Routing);
        Assert.Equal(ConnectorEnd.Attached("a", AnchorSide.Right), added.Source);
        Assert.Equal(ConnectorEnd.Attached("b", AnchorSide.Left), added.Target);
        Assert.Equal([added.Id], Editor.Selection);
        Assert.Null(Controller.PreviewConnector);
        Assert.Null(Controller.TargetShapeId);

        Editor.Undo();
        Assert.Empty(Editor.Document.Connectors);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void ADropAwayFromEveryAnchor_AttachesToTheAutoSide()
    {
        Drag(ARightHandle, new Point2D(470, 125));

        Assert.Equal(ConnectorEnd.Attached("b"), Assert.Single(Editor.Document.Connectors).Target);
    }

    [Fact]
    public void WhileDragging_ThePreviewFollows_AndTheTargetIsMarked()
    {
        Controller.OnPointerPressed(new PointerInput(ARightHandle, PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput(new Point2D(470, 125), PointerButton.None));

        Assert.Equal("b", Controller.TargetShapeId);
        Assert.Equal(ConnectorEnd.Attached("b"), Controller.PreviewConnector?.Target);
        Assert.Equal(ConnectorKind.Arrow, Controller.PreviewConnector?.Kind);
        Assert.Empty(Editor.Document.Connectors);
        Assert.Empty(Controller.VisibleConnectionHandles);

        Controller.OnPointerMoved(new PointerInput(new Point2D(300, 250), PointerButton.None));

        Assert.Null(Controller.TargetShapeId);
        Assert.Equal(ConnectorEnd.Free(new Point2D(300, 250)), Controller.PreviewConnector?.Target);
    }

    [Fact]
    public void ADropOnEmptyCanvas_LeavesAFreeEnd_Rounded()
    {
        Drag(ARightHandle, new Point2D(300.123, 250.456));

        Assert.Equal(ConnectorEnd.Free(new Point2D(300.12, 250.46)), Assert.Single(Editor.Document.Connectors).Target);
    }

    [Fact]
    public void ATinyDrag_OrADropOnTheSource_AddsNothing()
    {
        Drag(ARightHandle, ARightHandle + new Point2D(5, 0));
        Drag(ARightHandle, new Point2D(160, 130));

        Assert.Empty(Editor.Document.Connectors);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void Escape_CancelsConnecting()
    {
        Controller.OnPointerPressed(new PointerInput(ARightHandle, PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput(new Point2D(470, 125), PointerButton.None));

        Controller.Cancel();
        Controller.OnPointerReleased(new PointerInput(new Point2D(470, 125), PointerButton.Left));

        Assert.Null(Controller.PreviewConnector);
        Assert.False(Controller.IsBusy);
        Assert.Empty(Editor.Document.Connectors);
    }

    [Fact]
    public void ASelectedConnector_ShowsItsEndHandles()
    {
        WithConnectors();

        Editor.Select(["ab"]);

        Assert.Equal([new ConnectorEndHandle(true, new Point2D(220, 130)), new ConnectorEndHandle(false, new Point2D(400, 130))], Controller.EndHandles);

        Editor.Select(["ab", "a"]);
        Assert.Empty(Controller.EndHandles);
    }

    [Fact]
    public void DraggingAnEnd_ToAnotherShape_ReattachesIt_InOneUndoStep()
    {
        WithConnectors();
        Editor.Select(["ab"]);

        Drag(new Point2D(400, 130), new Point2D(160, 330));

        Assert.Equal(ConnectorEnd.Attached("c"), Editor.Document.Connectors[0].Target);
        Editor.Undo();
        Assert.Equal(ConnectorEnd.Attached("b"), Editor.Document.Connectors[0].Target);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void DraggingAnEnd_ToEmptyCanvas_FreesIt()
    {
        WithConnectors();
        Editor.Select(["ab"]);

        Drag(new Point2D(220, 130), new Point2D(300, 500));

        Assert.Equal(ConnectorEnd.Free(new Point2D(300, 500)), Editor.Document.Connectors[0].Source);
    }

    [Fact]
    public void DraggingAnEnd_OntoTheOtherEndsShape_ChangesNothing()
    {
        WithConnectors();
        Editor.Select(["ab"]);

        Drag(new Point2D(400, 130), new Point2D(160, 130));

        Assert.Equal(ConnectorEnd.Attached("b"), Editor.Document.Connectors[0].Target);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void Escape_CancelsAnEndDrag()
    {
        WithConnectors();
        Editor.Select(["ab"]);
        Controller.OnPointerPressed(new PointerInput(new Point2D(400, 130), PointerButton.Left));
        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 330), PointerButton.None));
        Assert.Equal(ConnectorEnd.Attached("c"), Editor.Document.Connectors[0].Target);

        Controller.Cancel();

        Assert.Equal(ConnectorEnd.Attached("b"), Editor.Document.Connectors[0].Target);
        Assert.False(Editor.IsDirty);
    }

    [Fact]
    public void SetConnectorEnd_RefusesASelfJoin_AndAMissingShape()
    {
        WithConnectors();

        Assert.False(Editor.SetConnectorEnd("ab", false, ConnectorEnd.Attached("a")));
        Assert.False(Editor.SetConnectorEnd("ab", true, ConnectorEnd.Attached("b")));
        Assert.False(Editor.SetConnectorEnd("ab", false, ConnectorEnd.Attached("missing")));
        Assert.False(Editor.SetConnectorEnd("missing", false, ConnectorEnd.Attached("c")));
        Assert.False(Editor.CanUndo);
        Assert.True(Editor.SetConnectorEnd("ab", false, ConnectorEnd.Attached("c", AnchorSide.Top)));
    }

    [Fact]
    public void ClickingAndRubberBanding_SelectConnectors()
    {
        WithConnectors();

        Click(new Point2D(310, 133));
        Assert.Equal(["ab"], Editor.Selection);

        Click(new Point2D(160, 130), InputModifiers.Shift);
        Assert.Equal(["a", "ab"], (IEnumerable<string>)[.. Editor.Selection.Order()]);

        Click(new Point2D(700, 50));
        Drag(new Point2D(300, 60), new Point2D(320, 250));
        Assert.Equal(["ab"], Editor.Selection);
    }

    [Fact]
    public void RightClickingAConnector_AsksForItsMenu()
    {
        WithConnectors();
        ContextTarget? asked = null;
        Controller.ContextRequested += (_, target) => asked = target;

        Controller.OnPointerPressed(new PointerInput(new Point2D(310, 130), PointerButton.Right));
        Controller.OnPointerReleased(new PointerInput(new Point2D(310, 130), PointerButton.Right));

        Assert.Equal(ContextTargetKind.Connector, asked?.Kind);
        Assert.Equal("ab", asked?.ElementId);
        Assert.Equal(["ab"], Editor.Selection);
    }

    [Fact]
    public void DeletingAShape_RemovesItsConnectors_AndOneUndoRestoresAll()
    {
        WithConnectors();
        Editor.Select(["a", "c"]);

        Assert.True(Editor.DeleteSelection());
        Assert.Empty(Editor.Document.Connectors);

        Editor.Undo();
        Assert.Equal(3, Editor.Document.Shapes.Count);
        Assert.Equal(["ab", "free"], [.. Editor.Document.Connectors.ConvertAll(connector => connector.Id)]);
    }

    [Fact]
    public void MovingASelection_MovesTheFreeEndsOfItsSelectedConnectors()
    {
        WithConnectors();
        Editor.Select(["c", "free"]);

        Drag(new Point2D(160, 330), new Point2D(180, 350));

        Assert.Equal(new Point2D(120, 320), new Point2D(Editor.Document.Shapes[2].X, Editor.Document.Shapes[2].Y));
        Assert.Equal(ConnectorEnd.Free(new Point2D(420, 350)), Editor.Document.Connectors[1].Target);

        Editor.Select(["c"]);
        Drag(new Point2D(180, 350), new Point2D(200, 370));
        Assert.Equal(ConnectorEnd.Free(new Point2D(420, 350)), Editor.Document.Connectors[1].Target);
    }

    [Fact]
    public void AConnectorWithBothEndsAttached_DoesNotMoveOnItsOwn()
    {
        WithConnectors();
        Editor.Select(["ab"]);

        Drag(new Point2D(310, 130), new Point2D(330, 160));

        Assert.False(Editor.IsDirty);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void TheActiveConnector_RaisesItsChange_OncePerChange()
    {
        int raised = 0;
        _session.ActiveConnectorChanged += (_, _) => raised++;

        _session.ActiveConnectorKind = ConnectorKind.Arrow;
        _session.ActiveConnectorKind = ConnectorKind.Dependency;
        _session.ActiveRouting = ConnectorRouting.Straight;

        Assert.Equal(2, raised);
    }

    [Fact]
    public void WithTheHandlesOff_NoneShows_AndAPressWhereOneWouldBeDrawsNoConnector()
    {
        Controller.ConnectionHandlesEnabled = false;

        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 130)));
        Assert.Null(Controller.HoveredShapeId);
        Assert.Empty(Controller.VisibleConnectionHandles);

        Controller.OnPointerMoved(new PointerInput(ARightHandle));
        Assert.Equal(CursorKind.Arrow, Controller.Cursor);

        Drag(ARightHandle, new Point2D(460, 130));

        Assert.Empty(Editor.Document.Connectors);
        Assert.Null(Controller.PreviewConnector);
    }

    [Fact]
    public void TurningTheHandlesOff_HidesThoseShowing()
    {
        int overlays = 0;
        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 130)));
        Assert.NotEmpty(Controller.VisibleConnectionHandles);
        Controller.OverlayChanged += (_, _) => overlays++;

        Controller.ConnectionHandlesEnabled = false;

        Assert.Empty(Controller.VisibleConnectionHandles);
        Assert.Null(Controller.HoveredShapeId);
        Assert.Equal(1, overlays);

        Controller.ConnectionHandlesEnabled = true;
        Controller.OnPointerMoved(new PointerInput(new Point2D(160, 131)));
        Assert.NotEmpty(Controller.VisibleConnectionHandles);
    }

    [Fact]
    public void WithTheHandlesOff_TheConnectorToolStillConnects()
    {
        Controller.ConnectionHandlesEnabled = false;
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Drag(new Point2D(160, 130), new Point2D(460, 130));

        Assert.Single(Editor.Document.Connectors);
    }
}
