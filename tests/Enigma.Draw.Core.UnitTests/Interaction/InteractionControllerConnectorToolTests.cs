using System.Collections.Generic;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class InteractionControllerConnectorToolTests
{
    // a: (100, 100)–(220, 160); b: (400, 100)–(520, 160); at 100 % on an 800 × 600 viewport.
    private readonly DiagramSession _session = new(
        new DiagramEditor(
            DiagramDocument.Empty with
            {
                Shapes = [new GeometricShape { Id = "a", X = 100, Y = 100 }, new GeometricShape { Id = "b", X = 400, Y = 100 }],
            },
            () => "n1"),
        ApproximateTextMeasurer.Instance);

    private readonly List<ContextTarget> _menus = [];
    private int _toolChanges;

    public InteractionControllerConnectorToolTests()
    {
        _session.Viewport.Size = new Size2D(800, 600);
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

    private void Drag(double fromX, double fromY, double toX, double toY)
    {
        Press(fromX, fromY);
        Move((fromX + toX) / 2, (fromY + toY) / 2);
        Move(toX, toY);
        Release(toX, toY);
    }

    [Fact]
    public void Arming_SetsTheToolAndTheActiveKind_AndAddsNothing()
    {
        Controller.BeginConnectorTool(ConnectorKind.Composition);

        Assert.Equal(ConnectorKind.Composition, Controller.ConnectorTool);
        Assert.True(Controller.IsToolArmed);
        Assert.Equal(ConnectorKind.Composition, _session.ActiveConnectorKind);
        Assert.Equal(1, _toolChanges);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void ADragFromAShapeToAnother_ConnectsThem_WithTheArmedKindAndTheActiveRouting_AndEndsTheMode()
    {
        _session.ActiveRouting = ConnectorRouting.Straight;
        Controller.BeginConnectorTool(ConnectorKind.Inheritance);

        Drag(160, 130, 460, 130);

        Connector connector = Assert.Single(Editor.Document.Connectors);
        Assert.Equal("n1", connector.Id);
        Assert.Equal(ConnectorKind.Inheritance, connector.Kind);
        Assert.Equal(ConnectorRouting.Straight, connector.Routing);
        Assert.Equal(ConnectorEnd.Attached("a", AnchorSide.Auto), connector.Source);
        Assert.Equal("b", connector.Target.ShapeId);
        Assert.Equal(["n1"], Editor.Selection);
        Assert.False(Controller.IsToolArmed);
        Assert.Null(Controller.PreviewConnector);
        Assert.Equal(2, _toolChanges);

        Editor.Undo();
        Assert.Empty(Editor.Document.Connectors);
    }

    [Fact]
    public void WhileDragging_TheConnectorIsPreviewed_AndTheTargetOutlined()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Press(160, 130);
        Move(300, 130);
        Move(460, 130);

        Assert.NotNull(Controller.PreviewConnector);
        Assert.Equal("b", Controller.TargetShapeId);
        Assert.Empty(Editor.Document.Connectors);
    }

    [Fact]
    public void ADropOnEmptyCanvas_LeavesAFreeEnd()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Drag(160, 130, 300, 400);

        Connector connector = Assert.Single(Editor.Document.Connectors);
        Assert.Equal(ConnectorEnd.Free(new Point2D(300, 400)), connector.Target);
        Assert.False(Controller.IsToolArmed);
    }

    [Fact]
    public void ADropOnTheSourceShape_OrAShortDrag_ConnectsNothing_AndKeepsTheModeArmed()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Drag(120, 130, 200, 130);
        Drag(160, 130, 163, 131);

        Assert.Empty(Editor.Document.Connectors);
        Assert.True(Controller.IsToolArmed);
        Assert.Null(Controller.PreviewConnector);
    }

    [Fact]
    public void APressOnEmptyCanvas_DoesNothing()
    {
        Editor.Select(["a"]);
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Drag(600, 400, 700, 500);

        Assert.Equal(["a"], Editor.Selection);
        Assert.Null(Controller.MarqueeScreen);
        Assert.Empty(Editor.Document.Connectors);
        Assert.True(Controller.IsToolArmed);
    }

    [Fact]
    public void HoveringAShape_OutlinesIt_AndLeavingTheCanvasClearsTheOutline()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Move(160, 130);
        Assert.Equal("a", Controller.TargetShapeId);
        Assert.Equal(CursorKind.Cross, Controller.Cursor);

        Move(300, 400);
        Assert.Null(Controller.TargetShapeId);

        Move(460, 130);
        Controller.OnPointerExited();
        Assert.Null(Controller.TargetShapeId);
    }

    [Fact]
    public void NoConnectionHandleShows_WhileArmed()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Move(160, 130);

        Assert.Empty(Controller.VisibleConnectionHandles);
    }

    [Fact]
    public void Escape_AndARightClick_EndTheMode_WithoutAMenu()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);
        Move(160, 130);
        Controller.Cancel();

        Assert.False(Controller.IsToolArmed);
        Assert.Null(Controller.TargetShapeId);

        Controller.BeginConnectorTool(ConnectorKind.Arrow);
        Press(160, 130, PointerButton.Right);
        Release(160, 130, PointerButton.Right);

        Assert.False(Controller.IsToolArmed);
        Assert.Empty(_menus);
    }

    [Fact]
    public void EscapeDuringTheDrag_CancelsTheDrag_ButKeepsTheMode()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);
        Press(160, 130);
        Move(300, 130);

        Controller.Cancel();

        Assert.Null(Controller.PreviewConnector);
        Assert.True(Controller.IsToolArmed);
        Assert.Empty(Editor.Document.Connectors);
    }

    [Fact]
    public void ArmingTheSameKindAgain_EndsTheMode()
    {
        Controller.BeginConnectorTool(ConnectorKind.Arrow);
        Controller.BeginConnectorTool(ConnectorKind.Arrow);

        Assert.False(Controller.IsToolArmed);
    }

    [Fact]
    public void ArmingTheConnectorTool_EndsAPlacement_AndTheOtherWayRound()
    {
        Shape ellipse = ShapeCatalog.Find("ellipse")!.Prototype;
        Controller.BeginPlacement(ellipse);

        Controller.BeginConnectorTool(ConnectorKind.Line);
        Assert.Null(Controller.PlacementPrototype);
        Assert.Equal(ConnectorKind.Line, Controller.ConnectorTool);

        Controller.BeginPlacement(ellipse);
        Assert.Null(Controller.ConnectorTool);
        Assert.Same(ellipse, Controller.PlacementPrototype);
    }

    [Fact]
    public void TheHandles_DrawTheKindLastArmed()
    {
        Controller.BeginConnectorTool(ConnectorKind.Dependency);
        Controller.CancelTool();

        // a's right connection handle sits 14 px right of its right edge.
        Move(160, 130);
        Drag(234, 130, 460, 130);

        Assert.Equal(ConnectorKind.Dependency, Assert.Single(Editor.Document.Connectors).Kind);
    }
}
