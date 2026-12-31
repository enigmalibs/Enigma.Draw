using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// The two gestures on connectors: drawing one from a shape, and dragging an end of the selected one;
/// and the handles that start them.
/// </summary>
/// <remarks>
/// <see cref="InteractionController"/> decides which gesture a press starts, and when it ends.
/// </remarks>
internal sealed class ConnectorGestures
{
    // The id of the connector being drawn; it never reaches the document.
    private const string PreviewId = "preview";

    private readonly DiagramSession _session;
    private readonly Action _overlayChanged;
    private Point2D _pressScreen;
    private string? _sourceShapeId;
    private AnchorSide _sourceSide;
    private string? _endConnectorId;
    private bool _endIsSource;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectorGestures"/> class.
    /// </summary>
    /// <param name="session">The session whose connectors it draws and changes.</param>
    /// <param name="overlayChanged">Called when what is drawn over the diagram changes.</param>
    public ConnectorGestures(DiagramSession session, Action overlayChanged)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _overlayChanged = overlayChanged ?? throw new ArgumentNullException(nameof(overlayChanged));
    }

    /// <summary>
    /// Gets the connector being drawn, which is not in the document yet.
    /// </summary>
    public Connector? Preview { get; private set; }

    /// <summary>
    /// Gets the shape an end would attach to if released now, or the one a drag would start from.
    /// </summary>
    public string? TargetShapeId { get; private set; }

    /// <summary>
    /// Gets the handles on the ends of the selected connector, when it is the only element selected.
    /// </summary>
    public IReadOnlyList<ConnectorEndHandle> EndHandles
        => Editor.Selection.Count == 1 && Editor.SelectedConnectors is [{ } connector]
            && ConnectorGeometry.TryRoute(connector, Editor.Document, out ConnectorRoute route)
                ? [new ConnectorEndHandle(true, Viewport.ToScreen(route.Start)), new ConnectorEndHandle(false, Viewport.ToScreen(route.End))]
                : [];

    private DiagramEditor Editor => _session.Editor;

    private Viewport Viewport => _session.Viewport;

    /// <summary>
    /// The end handle near a point of the screen.
    /// </summary>
    /// <param name="screen">The point.</param>
    /// <returns>The handle, or <see langword="null"/>.</returns>
    public ConnectorEndHandle? EndHandleAt(Point2D screen)
    {
        foreach (ConnectorEndHandle handle in EndHandles)
        {
            if ((handle.Screen - screen).Length <= InteractionController.EndHandleRadius)
            {
                return handle;
            }
        }

        return null;
    }

    /// <summary>
    /// The side of a shape whose connection handle is near a point of the screen.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="screen">The point.</param>
    /// <returns>The side, or <see langword="null"/>.</returns>
    public AnchorSide? ConnectionHandleAt(Shape shape, Point2D screen)
        => ConnectionHandles.HandleAt(ConnectionHandles.For(shape, Viewport), screen);

    /// <summary>
    /// The shape whose connection handles show when the pointer is at a point of the screen: the one
    /// under it, or one with a handle there.
    /// </summary>
    /// <param name="screen">The point.</param>
    /// <param name="current">
    /// The shape whose handles show now. It stays while the pointer is on one of them: they lie outside it.
    /// </param>
    /// <returns>The shape, or <see langword="null"/>.</returns>
    public Shape? ShapeToConnectAt(Point2D screen, Shape? current)
    {
        if (current is not null && ConnectionHandleAt(current, screen) is not null)
        {
            return current;
        }

        return HitTester.ShapeAt(Editor.Document, Viewport.ToWorld(screen))
            ?? Editor.Document.Shapes.FindLast(shape => ConnectionHandleAt(shape, screen) is not null);
    }

    /// <summary>
    /// Starts drawing a connector from a shape.
    /// </summary>
    /// <param name="source">The shape.</param>
    /// <param name="side">The side it starts from.</param>
    /// <param name="pressScreen">Where the button was pressed.</param>
    public void StartDrawing(Shape source, AnchorSide side, Point2D pressScreen)
    {
        _sourceShapeId = source.Id;
        _sourceSide = side;
        _pressScreen = pressScreen;
    }

    /// <summary>
    /// Draws the connector up to the pointer.
    /// </summary>
    /// <param name="screen">The pointer.</param>
    /// <param name="kind">The connector's kind.</param>
    public void Draw(Point2D screen, ConnectorKind kind)
    {
        if (_sourceShapeId is not { } source)
        {
            return;
        }

        (ConnectorEnd end, Shape? target, _) = Drop(screen, source);
        TargetShapeId = target?.Id;
        Preview = new Connector
        {
            Id = PreviewId,
            Kind = kind,
            Routing = _session.ActiveRouting,
            Source = ConnectorEnd.Attached(source, _sourceSide),
            Target = end,
        };
        _overlayChanged();
    }

    /// <summary>
    /// Adds the connector drawn to the document, unless the drag was too short or ended where it began.
    /// </summary>
    /// <param name="screen">Where the button was released.</param>
    /// <param name="kind">The connector's kind.</param>
    /// <returns><see langword="true"/> when a connector was added.</returns>
    public bool FinishDrawing(Point2D screen, ConnectorKind kind)
    {
        Draw(screen, kind);

        if (Preview is not { } preview
            || (screen - _pressScreen).Length < InteractionController.ConnectThreshold
            || Drop(screen, _sourceShapeId).OnExcluded)
        {
            return false;
        }

        Editor.AddConnector(preview with { Id = Editor.NewId() });

        return true;
    }

    /// <summary>
    /// Starts dragging an end of the selected connector.
    /// </summary>
    /// <param name="handle">The end's handle.</param>
    /// <param name="pressScreen">Where the button was pressed.</param>
    public void StartEndDrag(ConnectorEndHandle handle, Point2D pressScreen)
    {
        _endConnectorId = Editor.SelectedConnectors[0].Id;
        _endIsSource = handle.IsSource;
        _pressScreen = pressScreen;
    }

    /// <summary>
    /// Shows the dragged end where the pointer is.
    /// </summary>
    /// <param name="screen">The pointer.</param>
    public void DragEnd(Point2D screen)
    {
        if (!PastThreshold(screen) || _endConnectorId is not { } id)
        {
            return;
        }

        bool source = _endIsSource;
        Editor.Preview(document => DraggedEnd(screen, document) is { } end
            && document.Connectors.FirstOrDefault(connector => connector.Id == id) is { } connector
                ? DocumentEdits.ReplaceConnector(document, source ? connector with { Source = end } : connector with { Target = end })
                : document);
        _overlayChanged();
    }

    /// <summary>
    /// Leaves the dragged end where the pointer is, as one undo step.
    /// </summary>
    /// <param name="screen">Where the button was released.</param>
    public void FinishEndDrag(Point2D screen)
    {
        Editor.CancelPreview();

        if (PastThreshold(screen) && _endConnectorId is { } id && DraggedEnd(screen, Editor.Document) is { } end)
        {
            Editor.SetConnectorEnd(id, _endIsSource, end);
        }
    }

    /// <summary>
    /// Sets the shape outlined as the target.
    /// </summary>
    /// <param name="id">The shape's id, or <see langword="null"/> for none.</param>
    public void SetTarget(string? id)
    {
        if (TargetShapeId != id)
        {
            TargetShapeId = id;
            _overlayChanged();
        }
    }

    /// <summary>
    /// Ends the gesture: nothing is drawn or outlined any more.
    /// </summary>
    public void End()
    {
        _sourceShapeId = null;
        _endConnectorId = null;

        if (Preview is not null || TargetShapeId is not null)
        {
            Preview = null;
            TargetShapeId = null;
            _overlayChanged();
        }
    }

    private bool PastThreshold(Point2D screen) => (screen - _pressScreen).Length > InteractionController.DragThreshold;

    // Where a dragged connector end lands: on the topmost shape under it, unless that is the shape
    // excluded (the connector's other end), else free at the pointer.
    private (ConnectorEnd End, Shape? Target, bool OnExcluded) Drop(Point2D screen, string? excluded)
    {
        Point2D world = Viewport.ToWorld(screen);
        Shape? hit = HitTester.ShapeAt(Editor.Document, world);

        return hit is not null && hit.Id != excluded
            ? (ConnectorEnd.Attached(hit.Id, ConnectionHandles.SnapSide(hit, Viewport, screen)), hit, false)
            : (ConnectorEnd.Free(GeometryRounding.Round(world)), null, hit is not null);
    }

    // Where a moved connector end lands (not a connector being drawn, which keeps Drop): at the point
    // of a side of the topmost shape near the pointer; on the automatic side when dropped inside a
    // shape away from its sides; else free. The connector's other shape refuses it.
    private (ConnectorEnd End, Shape? Target, bool OnExcluded) PlaceEnd(Point2D screen, string? excluded)
    {
        Point2D world = Viewport.ToWorld(screen);
        double reach = ConnectionHandles.FaceDistance / Viewport.Zoom;
        IReadOnlyList<Shape> shapes = Editor.Document.Shapes;

        for (int i = shapes.Count - 1; i >= 0; i--)
        {
            Shape shape = shapes[i];
            Point2D local = ShapeBounds.WorldToLocal(shape, world);

            if (local.X < -reach || local.Y < -reach || local.X > shape.Width + reach || local.Y > shape.Height + reach)
            {
                continue;
            }

            bool inside = local.X >= 0 && local.Y >= 0 && local.X <= shape.Width && local.Y <= shape.Height;
            ConnectorEnd? end = ConnectionHandles.SideAt(shape, Viewport, screen) is { } placed
                ? ConnectorEnd.Attached(shape.Id, placed.Side, placed.Position)
                : inside ? ConnectorEnd.Attached(shape.Id) : null;

            // Near the box but far from the outline (an ellipse's corner): look at the shapes below.
            if (end is null)
            {
                continue;
            }

            return shape.Id == excluded ? (ConnectorEnd.Free(GeometryRounding.Round(world)), null, true) : (end, shape, false);
        }

        return (ConnectorEnd.Free(GeometryRounding.Round(world)), null, false);
    }

    // Where the dragged end goes; null on the connector's other shape, which it may not join.
    private ConnectorEnd? DraggedEnd(Point2D screen, DiagramDocument document)
    {
        if (document.Connectors.FirstOrDefault(connector => connector.Id == _endConnectorId) is not { } connector)
        {
            return null;
        }

        (ConnectorEnd end, Shape? target, bool onOtherShape) = PlaceEnd(screen, (_endIsSource ? connector.Target : connector.Source).ShapeId);
        TargetShapeId = target?.Id;

        return onOtherShape ? null : end;
    }
}
