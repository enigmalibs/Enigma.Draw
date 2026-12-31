using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// Turns plain pointer and keyboard input into edits of a session's document and moves of its
/// viewport. The canvas only translates events and paints what this exposes, so every gesture is
/// testable without a window.
/// </summary>
public sealed class InteractionController
{
    /// <summary>How far, in screen pixels, a press must move before it becomes a drag.</summary>
    public const double DragThreshold = 3;

    /// <summary>The distance an arrow key moves the selection.</summary>
    public const double NudgeStep = 1;

    /// <summary>The distance an arrow key moves the selection with <c>Shift</c>.</summary>
    public const double ShiftNudgeStep = 10;

    /// <summary>The distance an arrow key moves the selection with <c>Control</c>.</summary>
    public const double ControlNudgeStep = 50;

    /// <summary>How far, in screen pixels, a drag from a connection handle must go to draw a connector.</summary>
    public const double ConnectThreshold = 8;

    /// <summary>How far, in screen pixels, from a connector's line a press still takes it.</summary>
    public const double ConnectorHitTolerance = 6;

    /// <summary>How close, in screen pixels, a press must land to a connector end handle to take it.</summary>
    public const double EndHandleRadius = 7;

    /// <summary>How far, in screen pixels, a classifier's "+" handles sit right of its right edge.</summary>
    public const double AddHandleOffset = 14;

    private readonly DiagramSession _session;
    private readonly ConnectorGestures _connectors;
    private readonly ShapeHandleGestures _shapeHandles;
    private Gesture _gesture;
    private PointerButton _gestureButton;
    private Point2D _pressScreen;
    private Point2D _lastScreen;
    private Point2D? _rightPress;
    private ImmutableHashSet<string> _gestureSelection = [];
    private bool _marqueeAdds;
    private bool _pointerOver;
    private Shape? _ghostPrototype;

    /// <summary>
    /// Initializes a new instance of the <see cref="InteractionController"/> class.
    /// </summary>
    /// <param name="session">The session it drives.</param>
    public InteractionController(DiagramSession session)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _connectors = new ConnectorGestures(session, RaiseOverlayChanged);
        _shapeHandles = new ShapeHandleGestures(session);
    }

    /// <summary>
    /// Raised when what the canvas draws over the diagram, or its cursor, changes.
    /// </summary>
    public event EventHandler? OverlayChanged;

    /// <summary>
    /// Raised when a text should be edited in place: a double-click on a shape or a connector, or <c>F2</c>.
    /// </summary>
    public event EventHandler<TextEditTarget>? TextEditRequested;

    /// <summary>
    /// Raised when a context menu is asked for: a right click that did not drag, or the keyboard.
    /// </summary>
    public event EventHandler<ContextTarget>? ContextRequested;

    /// <summary>
    /// Raised when a creation mode is armed or ends.
    /// </summary>
    public event EventHandler? ToolChanged;

    /// <summary>
    /// Gets where the last context menu was asked for, in world units, or <see langword="null"/>.
    /// </summary>
    public Point2D? LastContextPoint { get; private set; }

    /// <summary>
    /// Gets the shape the next left click on the canvas adds, centred where it lands; <see langword="null"/>
    /// when no shape is being placed.
    /// </summary>
    public Shape? PlacementPrototype { get; private set; }

    /// <summary>
    /// Gets the shape being placed, centred on the pointer, as the canvas draws it under the pointer;
    /// <see langword="null"/> when no shape is being placed or the pointer is not over the canvas.
    /// </summary>
    public Shape? PlacementGhost
    {
        get
        {
            // The only gesture a creation mode allows is a pan, under which the ghost stays put.
            if (_ghostPrototype is not { } prototype || !_pointerOver)
            {
                return null;
            }

            Point2D centre = Viewport.ToWorld(_lastScreen);

            return prototype with { X = centre.X - (prototype.Width / 2), Y = centre.Y - (prototype.Height / 2) };
        }
    }

    /// <summary>
    /// Gets the kind of connector a drag from one shape to another draws; <see langword="null"/> when
    /// no connector is being drawn this way.
    /// </summary>
    public ConnectorKind? ConnectorTool { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a creation mode is armed: the next click or drag on the canvas
    /// creates something instead of selecting.
    /// </summary>
    public bool IsToolArmed => PlacementPrototype is not null || ConnectorTool is not null;

    private enum Gesture
    {
        None,
        Pan,
        PressedOnShape,
        Moving,
        Marquee,
        Resizing,
        Rotating,
        Connecting,
        DraggingEnd,
    }

    /// <summary>
    /// Gets the rubber band being drawn, in screen coordinates; <see langword="null"/> when there is none.
    /// </summary>
    public Rect2D? MarqueeScreen { get; private set; }

    /// <summary>
    /// Gets the pointer shape to show.
    /// </summary>
    public CursorKind Cursor { get; private set; }

    /// <summary>
    /// Gets the handles to draw: those of the selected shape when exactly one unpinned shape is
    /// selected — with a "+" per member compartment for a classifier — else none.
    /// </summary>
    public IReadOnlyList<HandlePosition> Handles
        => _shapeHandles.Handles;

    /// <summary>
    /// Gets the shape whose connection handles show: the one under the pointer while no gesture is
    /// under way, or the one whose handle is under it; <see langword="null"/> when there is none.
    /// </summary>
    public string? HoveredShapeId { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether connection handles appear around the shape under the
    /// pointer, to draw a connector from. Off, no shape is hovered and a press near a shape's edge
    /// acts as anywhere else.
    /// </summary>
    public bool ConnectionHandlesEnabled
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;

                if (!value)
                {
                    SetHovered(null);
                }
            }
        }
    } = true;

    /// <summary>
    /// Gets the connection handles to draw: those of the hovered shape while no gesture is under way.
    /// </summary>
    public IReadOnlyList<ConnectionHandle> VisibleConnectionHandles
        => _gesture == Gesture.None && !IsPanKeyDown && !IsToolArmed && ConnectionHandlesEnabled && FindShape(HoveredShapeId) is { } shape
            ? ConnectionHandles.For(shape, Viewport)
            : [];

    /// <summary>
    /// Gets the connector being drawn from a connection handle, which is not in the document yet;
    /// <see langword="null"/> when there is none.
    /// </summary>
    public Connector? PreviewConnector => _connectors.Preview;

    /// <summary>
    /// Gets the shape a dragged connector end would attach to if released now, or, while the connector
    /// tool is armed, the shape a drag would start from; <see langword="null"/> when there is none.
    /// </summary>
    public string? TargetShapeId => _connectors.TargetShapeId;

    /// <summary>
    /// Gets the handles on the two ends of the selected connector, when exactly one connector is
    /// selected and it has a route; else none.
    /// </summary>
    public IReadOnlyList<ConnectorEndHandle> EndHandles
        => _connectors.EndHandles;

    /// <summary>
    /// Gets a value indicating whether a gesture is under way.
    /// </summary>
    public bool IsBusy => _gesture != Gesture.None;

    /// <summary>
    /// Gets or sets a value indicating whether the pan key (<c>Space</c>) is held, so a left drag pans.
    /// </summary>
    public bool IsPanKeyDown
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                UpdateCursor(_lastScreen);
            }
        }
    }

    // The kind of the connector being drawn: the armed tool's, else the session's.
    private ConnectorKind DrawnKind => ConnectorTool ?? _session.ActiveConnectorKind;

    private DiagramEditor Editor => _session.Editor;

    private Viewport Viewport => _session.Viewport;

    /// <summary>
    /// Handles a button press.
    /// </summary>
    /// <param name="input">The press.</param>
    public void OnPointerPressed(PointerInput input)
    {
        _lastScreen = input.Screen;
        _pointerOver = true;

        if (_gesture != Gesture.None)
        {
            return;
        }

        if (input.Button == PointerButton.Middle || (input.Button == PointerButton.Left && IsPanKeyDown))
        {
            Start(Gesture.Pan, input);
            SetCursor(CursorKind.Hand);
            return;
        }

        if (PlacementPrototype is { } prototype)
        {
            // A left click places the shape; a right click gives up, and asks for no menu.
            if (input.Button == PointerButton.Left)
            {
                Place(prototype, input.Screen);
            }
            else if (input.Button == PointerButton.Right)
            {
                CancelTool();
            }

            return;
        }

        if (ConnectorTool is not null)
        {
            // A drag from a shape draws the connector; a press elsewhere does nothing.
            if (input.Button == PointerButton.Left && HitTester.ShapeAt(Editor.Document, Viewport.ToWorld(input.Screen)) is { } source)
            {
                StartConnecting(source, AnchorSide.Auto, input);
            }
            else if (input.Button == PointerButton.Right)
            {
                CancelTool();
            }

            return;
        }

        if (input.Button == PointerButton.Left && _shapeHandles.Target is { } target
            && SelectionHandles.HandleAt(Handles, input.Screen) is { } handle)
        {
            PressHandle(target, handle, input);
            return;
        }

        if (input.Button == PointerButton.Left && _connectors.EndHandleAt(input.Screen) is { } end)
        {
            StartEndDrag(end, input);
            return;
        }

        UpdateHover(input.Screen);

        if (input.Button == PointerButton.Left && FindShape(HoveredShapeId) is { } hovered
            && _connectors.ConnectionHandleAt(hovered, input.Screen) is { } side)
        {
            StartConnecting(hovered, side, input);
            return;
        }

        string? hit = ElementAt(input.Screen);

        if (input.Button == PointerButton.Right)
        {
            if (hit is not null && !Editor.Selection.Contains(hit))
            {
                Editor.Select([hit]);
            }

            _rightPress = input.Screen;
            return;
        }

        if (input.Button != PointerButton.Left)
        {
            return;
        }

        bool adds = (input.Modifiers & (InputModifiers.Shift | InputModifiers.Control)) != 0;

        if (hit is not null && input.ClickCount >= 2 && !adds
            && TextEditTargets.At(hit, FindShape(hit), Viewport.ToWorld(input.Screen), _session.Measurer) is { } text)
        {
            Editor.Select([hit]);
            TextEditRequested?.Invoke(this, text);
            return;
        }

        if (hit is not null)
        {
            if (adds)
            {
                Editor.ToggleSelection(hit);
                return;
            }

            if (!Editor.Selection.Contains(hit))
            {
                Editor.Select([hit]);
            }

            Start(Gesture.PressedOnShape, input);
            return;
        }

        if (!adds)
        {
            Editor.ClearSelection();
        }

        Start(Gesture.Marquee, input);
        _marqueeAdds = adds;
    }

    /// <summary>
    /// Handles a pointer move, with or without a button held.
    /// </summary>
    /// <param name="input">The move.</param>
    public void OnPointerMoved(PointerInput input)
    {
        Point2D previous = _lastScreen;
        _lastScreen = input.Screen;
        _pointerOver = true;

        // A right drag is not a click: it asks for no menu.
        if (_rightPress is { } rightPress && (input.Screen - rightPress).Length > DragThreshold)
        {
            _rightPress = null;
        }

        switch (_gesture)
        {
            case Gesture.Pan:
                Viewport.PanBy(input.Screen.X - previous.X, input.Screen.Y - previous.Y);
                break;

            case Gesture.None when IsToolArmed:
                UpdateCursor(input.Screen);

                if (ConnectorTool is not null)
                {
                    // The shape a drag would start from is outlined.
                    _connectors.SetTarget(HitTester.ShapeAt(Editor.Document, Viewport.ToWorld(input.Screen))?.Id);
                }
                else
                {
                    // The ghost follows the pointer.
                    RaiseOverlayChanged();
                }

                break;

            case Gesture.PressedOnShape:
                if (PastThreshold(input.Screen))
                {
                    _gesture = Gesture.Moving;
                    Editor.BeginPreview();
                    PreviewMove(input);
                }

                break;

            case Gesture.Moving:
                PreviewMove(input);
                break;

            case Gesture.Resizing:
            case Gesture.Rotating:
                _shapeHandles.Drag(input);
                break;

            case Gesture.Connecting:
                _connectors.Draw(input.Screen, DrawnKind);
                break;

            case Gesture.DraggingEnd:
                _connectors.DragEnd(input.Screen);
                break;

            case Gesture.Marquee:
                if (MarqueeScreen is not null || PastThreshold(input.Screen))
                {
                    MarqueeScreen = Rect2D.FromPoints(_pressScreen, input.Screen);
                    RaiseOverlayChanged();
                }

                break;

            default:
                UpdateCursor(input.Screen);
                break;
        }
    }

    /// <summary>
    /// Handles a button release, ending the gesture that button started.
    /// </summary>
    /// <param name="input">The release.</param>
    public void OnPointerReleased(PointerInput input)
    {
        _lastScreen = input.Screen;

        if (input.Button == PointerButton.Right && _rightPress is { } rightPress)
        {
            _rightPress = null;

            if ((input.Screen - rightPress).Length <= DragThreshold && _gesture == Gesture.None)
            {
                Point2D world = Viewport.ToWorld(input.Screen);
                ContextTarget target = ElementAt(input.Screen) is not { } id ? new ContextTarget(ContextTargetKind.Canvas, null, world)
                    : FindShape(id) is not null ? new ContextTarget(ContextTargetKind.Shape, id, world)
                    : new ContextTarget(ContextTargetKind.Connector, id, world);
                RaiseContextRequested(target);
            }

            return;
        }

        if (_gesture == Gesture.None || input.Button != _gestureButton)
        {
            return;
        }

        switch (_gesture)
        {
            case Gesture.Moving:
            case Gesture.Resizing:
            case Gesture.Rotating:
                Editor.CommitPreview();
                break;

            case Gesture.Marquee when MarqueeScreen is { } band:
                Rect2D world = Rect2D.FromPoints(Viewport.ToWorld(band.TopLeft), Viewport.ToWorld(band.BottomRight));
                // Shapes win over connectors; a band holding no shape takes the connectors.
                IReadOnlyList<string> inside = HitTester.MarqueeSelection(Editor.Document, world);
                Editor.Select(_marqueeAdds ? _gestureSelection.Union(inside) : inside);
                break;

            case Gesture.Connecting:
                // The connector tool draws one connector; a failed drag leaves it armed.
                if (_connectors.FinishDrawing(input.Screen, DrawnKind))
                {
                    CancelTool();
                }

                break;

            case Gesture.DraggingEnd:
                _connectors.FinishEndDrag(input.Screen);
                break;
        }

        End();
    }

    /// <summary>
    /// <c>Esc</c>: cancels the gesture under way, restoring the document; when there is none, ends the
    /// creation mode armed, else clears the selection.
    /// </summary>
    public void Cancel()
    {
        if (_gesture == Gesture.None)
        {
            if (IsToolArmed)
            {
                CancelTool();
            }
            else
            {
                Editor.ClearSelection();
            }

            return;
        }

        if (_gesture is Gesture.Moving or Gesture.Resizing or Gesture.Rotating or Gesture.DraggingEnd)
        {
            Editor.CancelPreview();
        }

        End();
    }

    /// <summary>
    /// Arms the placement of a shape: a ghost of it follows the pointer over the canvas, and the next
    /// left click adds it there, centred, as one undo step. Arming the shape already armed ends the
    /// mode instead. Ignored during a gesture.
    /// </summary>
    /// <param name="prototype">The shape to add; its id and position are replaced when it is placed.</param>
    public void BeginPlacement(Shape prototype)
    {
        ArgumentNullException.ThrowIfNull(prototype);

        if (_gesture != Gesture.None)
        {
            return;
        }

        if (ReferenceEquals(PlacementPrototype, prototype))
        {
            CancelTool();
            return;
        }

        ConnectorTool = null;
        _connectors.SetTarget(null);
        PlacementPrototype = prototype;

        // A classifier is drawn at the size the editor will give it.
        _ghostPrototype = prototype is UmlClassifierShape classifier ? UmlClassifierLayout.Normalize(classifier, _session.Measurer) : prototype;
        SetHovered(null);
        ToolChanged?.Invoke(this, EventArgs.Empty);
        RefreshCursor();
        RaiseOverlayChanged();
    }

    /// <summary>
    /// Arms the connector tool: a drag from one shape to another draws a connector of a kind, with the
    /// active routing, as one undo step, and ends the mode. The kind becomes the session's active kind,
    /// the one connection handles draw. Arming the kind already armed ends the mode instead. Ignored
    /// during a gesture.
    /// </summary>
    /// <param name="kind">The kind.</param>
    public void BeginConnectorTool(ConnectorKind kind)
    {
        if (_gesture != Gesture.None)
        {
            return;
        }

        if (ConnectorTool == kind)
        {
            CancelTool();
            return;
        }

        PlacementPrototype = null;
        _ghostPrototype = null;
        ConnectorTool = kind;
        _session.ActiveConnectorKind = kind;
        SetHovered(null);
        _connectors.SetTarget(_pointerOver ? HitTester.ShapeAt(Editor.Document, Viewport.ToWorld(_lastScreen))?.Id : null);
        ToolChanged?.Invoke(this, EventArgs.Empty);
        RefreshCursor();
        RaiseOverlayChanged();
    }

    /// <summary>
    /// Ends the creation mode armed, if any, creating nothing.
    /// </summary>
    public void CancelTool()
    {
        if (!IsToolArmed)
        {
            return;
        }

        PlacementPrototype = null;
        _ghostPrototype = null;
        ConnectorTool = null;

        if (_gesture == Gesture.None)
        {
            _connectors.SetTarget(null);
        }

        ToolChanged?.Invoke(this, EventArgs.Empty);
        RefreshCursor();
        RaiseOverlayChanged();
    }

    /// <summary>
    /// An arrow key: moves the selection by 1, 10 with <c>Shift</c>, 50 with <c>Control</c>, as one
    /// undo step. Ignored during a gesture.
    /// </summary>
    /// <param name="direction">The arrow.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <returns><see langword="true"/> when anything moved.</returns>
    public bool Nudge(NudgeDirection direction, InputModifiers modifiers)
    {
        if (_gesture != Gesture.None)
        {
            return false;
        }

        double step = modifiers.HasFlag(InputModifiers.Control) ? ControlNudgeStep
            : modifiers.HasFlag(InputModifiers.Shift) ? ShiftNudgeStep
            : NudgeStep;

        (double dx, double dy) = direction switch
        {
            NudgeDirection.Left => (-step, 0d),
            NudgeDirection.Right => (step, 0d),
            NudgeDirection.Up => (0d, -step),
            _ => (0d, step),
        };

        return Editor.MoveSelection(dx, dy);
    }

    /// <summary>
    /// Asks for a context menu from the keyboard: on the first selected shape, at its centre; else on
    /// the first selected connector, at its middle; else on the canvas, at the centre of the view.
    /// </summary>
    public void RequestContextMenu()
    {
        if (_gesture != Gesture.None)
        {
            return;
        }

        if (Editor.SelectedShapes is [{ } first, ..])
        {
            RaiseContextRequested(new ContextTarget(ContextTargetKind.Shape, first.Id, first.Center));
        }
        else if (Editor.SelectedConnectors is [{ } connector, ..] && ConnectorGeometry.TryRoute(connector, Editor.Document, out ConnectorRoute route))
        {
            RaiseContextRequested(new ContextTarget(ContextTargetKind.Connector, connector.Id, route.PointAt(0.5)));
        }
        else
        {
            RaiseContextRequested(new ContextTarget(ContextTargetKind.Canvas, null, Viewport.VisibleWorld.Center));
        }
    }

    /// <summary>
    /// <c>F2</c>: asks to edit the text of the selected shape, when exactly one geometric shape is selected,
    /// the name of the selected classifier, or the middle label of the selected connector.
    /// </summary>
    /// <returns><see langword="true"/> when an edit was requested.</returns>
    public bool RequestTextEdit()
    {
        if (_gesture != Gesture.None || TextEditTargets.ForSelection(Editor) is not { } target)
        {
            return false;
        }

        TextEditRequested?.Invoke(this, target);

        return true;
    }

    /// <summary>
    /// Asks to type a new row into the selected classifier: an attribute or an operation, or a literal
    /// of an enumeration.
    /// </summary>
    /// <param name="part"><see cref="TextEditPart.UmlAttribute"/>, <see cref="TextEditPart.UmlOperation"/> or <see cref="TextEditPart.UmlLiteral"/>.</param>
    /// <returns><see langword="true"/> when exactly one classifier is selected and has that compartment.</returns>
    public bool RequestNewRow(TextEditPart part)
    {
        if (TextEditTargets.NewRow(Editor, part) is not { } target)
        {
            return false;
        }

        TextEditRequested?.Invoke(this, target);

        return true;
    }

    private void PressHandle(Shape shape, HandleKind handle, PointerInput input)
    {
        if (ShapeHandleGestures.AddedBy(handle) is { } part)
        {
            TextEditRequested?.Invoke(this, new TextEditTarget(shape.Id, part, -1, IsNew: true));
            return;
        }

        if (handle == HandleKind.Rotate && input.ClickCount >= 2)
        {
            Editor.ResetRotation();
            return;
        }

        Start(handle == HandleKind.Rotate ? Gesture.Rotating : Gesture.Resizing, input);
        _shapeHandles.Start(shape, handle, input.Screen);
        SetCursor(ShapeHandleGestures.CursorFor(handle));
        Editor.BeginPreview();
    }

    private void Start(Gesture gesture, PointerInput input)
    {
        _gesture = gesture;
        _gestureButton = input.Button;
        _pressScreen = input.Screen;
        _gestureSelection = Editor.Selection;
    }

    private void End()
    {
        _gesture = Gesture.None;
        _gestureButton = PointerButton.None;
        _shapeHandles.End();
        _connectors.End();

        if (MarqueeScreen is not null)
        {
            MarqueeScreen = null;
            RaiseOverlayChanged();
        }

        UpdateCursor(_lastScreen);
    }

    private void RaiseContextRequested(ContextTarget target)
    {
        LastContextPoint = target.World;
        ContextRequested?.Invoke(this, target);
    }

    private bool PastThreshold(Point2D screen) => (screen - _pressScreen).Length > DragThreshold;

    // Ends the mode first, so the shape added is drawn without its ghost; a classifier opens its name.
    private void Place(Shape prototype, Point2D screen)
    {
        CancelTool();

        Shape placed = Editor.AddCentred(prototype, Viewport.ToWorld(screen));

        if (placed is UmlClassifierShape)
        {
            TextEditRequested?.Invoke(this, new TextEditTarget(placed.Id, TextEditPart.UmlName));
        }
    }

    // The cursor for where the pointer was last seen; the arrow when it is not over the canvas.
    private void RefreshCursor()
    {
        if (_pointerOver)
        {
            UpdateCursor(_lastScreen);
        }
        else
        {
            SetCursor(CursorKind.Arrow);
        }
    }

    private void PreviewMove(PointerInput input)
    {
        Point2D delta = (input.Screen - _pressScreen) / Viewport.Zoom;

        if (input.Modifiers.HasFlag(InputModifiers.Shift))
        {
            delta = Math.Abs(delta.X) >= Math.Abs(delta.Y) ? delta with { Y = 0 } : delta with { X = 0 };
        }

        ImmutableHashSet<string> moving = _gestureSelection;
        Editor.Preview(document => DocumentEdits.Move(document, moving, delta.X, delta.Y));
    }

    private void UpdateCursor(Point2D screen)
    {
        if (_gesture == Gesture.Pan || IsPanKeyDown)
        {
            SetCursor(CursorKind.Hand);
            return;
        }

        if (_gesture != Gesture.None)
        {
            return;
        }

        if (IsToolArmed)
        {
            SetCursor(CursorKind.Cross);
            return;
        }

        UpdateHover(screen);

        if (_shapeHandles.Target is not null && SelectionHandles.HandleAt(Handles, screen) is { } handle)
        {
            SetCursor(ShapeHandleGestures.CursorFor(handle));
            return;
        }

        if (_connectors.EndHandleAt(screen) is not null
            || (FindShape(HoveredShapeId) is { } hovered && _connectors.ConnectionHandleAt(hovered, screen) is not null))
        {
            SetCursor(CursorKind.Cross);
            return;
        }

        string? hit = ElementAt(screen);
        bool movable = hit is not null && Editor.Selection.Contains(hit)
            && (FindShape(hit) is { Pinned: false }
                || Editor.Document.Connectors.FirstOrDefault(connector => connector.Id == hit) is { } connector
                    && (connector.Source.ShapeId is null || connector.Target.ShapeId is null));

        SetCursor(movable ? CursorKind.Move : CursorKind.Arrow);
    }

    /// <summary>
    /// The pointer left the canvas: no shape is hovered any more.
    /// </summary>
    public void OnPointerExited()
    {
        _pointerOver = false;

        if (_gesture == Gesture.None)
        {
            SetHovered(null);

            // The ghost and the outline are drawn only while the pointer is over the canvas.
            if (IsToolArmed)
            {
                _connectors.SetTarget(null);
                RaiseOverlayChanged();
            }
        }
    }

    private Shape? FindShape(string? id) => id is null ? null : Editor.Document.Shapes.FirstOrDefault(shape => shape.Id == id);

    private string? ElementAt(Point2D screen)
        => HitTester.ElementAt(Editor.Document, Viewport.ToWorld(screen), ConnectorHitTolerance / Viewport.Zoom);

    private void UpdateHover(Point2D screen)
        => SetHovered(ConnectionHandlesEnabled ? _connectors.ShapeToConnectAt(screen, FindShape(HoveredShapeId))?.Id : null);

    private void SetHovered(string? id)
    {
        if (HoveredShapeId != id)
        {
            HoveredShapeId = id;
            RaiseOverlayChanged();
        }
    }

    private void StartConnecting(Shape shape, AnchorSide side, PointerInput input)
    {
        Start(Gesture.Connecting, input);
        _connectors.StartDrawing(shape, side, input.Screen);
        SetHovered(null);
        SetCursor(CursorKind.Cross);
        _connectors.Draw(input.Screen, DrawnKind);
    }

    private void StartEndDrag(ConnectorEndHandle handle, PointerInput input)
    {
        Start(Gesture.DraggingEnd, input);
        _connectors.StartEndDrag(handle, input.Screen);
        SetCursor(CursorKind.Cross);
        Editor.BeginPreview();
    }

    private void SetCursor(CursorKind cursor)
    {
        if (Cursor != cursor)
        {
            Cursor = cursor;
            RaiseOverlayChanged();
        }
    }

    private void RaiseOverlayChanged() => OverlayChanged?.Invoke(this, EventArgs.Empty);
}
