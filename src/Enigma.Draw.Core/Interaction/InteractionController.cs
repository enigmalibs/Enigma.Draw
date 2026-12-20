using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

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

    private readonly DiagramSession _session;
    private Gesture _gesture;
    private PointerButton _gestureButton;
    private Point2D _pressScreen;
    private Point2D _lastScreen;
    private Point2D? _rightPress;
    private ImmutableHashSet<string> _gestureSelection = [];
    private bool _marqueeAdds;
    private HandleKind _handle;
    private Shape? _handleShape;
    private Point2D _handleGrabOffset;

    /// <summary>
    /// Initializes a new instance of the <see cref="InteractionController"/> class.
    /// </summary>
    /// <param name="session">The session it drives.</param>
    public InteractionController(DiagramSession session)
        => _session = session ?? throw new ArgumentNullException(nameof(session));

    /// <summary>
    /// Raised when what the canvas draws over the diagram, or its cursor, changes.
    /// </summary>
    public event EventHandler? OverlayChanged;

    /// <summary>
    /// Raised when a text should be edited in place: a double-click on a shape, or <c>F2</c>.
    /// </summary>
    public event EventHandler<TextEditTarget>? TextEditRequested;

    /// <summary>
    /// Raised when a context menu is asked for: a right click that did not drag, or the keyboard.
    /// </summary>
    public event EventHandler<ContextTarget>? ContextRequested;

    /// <summary>
    /// Gets where the last context menu was asked for, in world units, or <see langword="null"/>.
    /// </summary>
    public Point2D? LastContextPoint { get; private set; }

    private enum Gesture
    {
        None,
        Pan,
        PressedOnShape,
        Moving,
        Marquee,
        Resizing,
        Rotating,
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
    /// selected, else none.
    /// </summary>
    public IReadOnlyList<HandlePosition> Handles
        => HandleTarget() is { } shape ? SelectionHandles.For(shape, Viewport) : [];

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

    private DiagramEditor Editor => _session.Editor;

    private Viewport Viewport => _session.Viewport;

    /// <summary>
    /// Handles a button press.
    /// </summary>
    /// <param name="input">The press.</param>
    public void OnPointerPressed(PointerInput input)
    {
        _lastScreen = input.Screen;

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

        if (input.Button == PointerButton.Left && HandleTarget() is { } target
            && SelectionHandles.HandleAt(SelectionHandles.For(target, Viewport), input.Screen) is { } handle)
        {
            PressHandle(target, handle, input);
            return;
        }

        Shape? hit = HitTester.ShapeAt(Editor.Document, Viewport.ToWorld(input.Screen));

        if (input.Button == PointerButton.Right)
        {
            if (hit is not null && !Editor.Selection.Contains(hit.Id))
            {
                Editor.Select([hit.Id]);
            }

            _rightPress = input.Screen;
            return;
        }

        if (input.Button != PointerButton.Left)
        {
            return;
        }

        bool adds = (input.Modifiers & (InputModifiers.Shift | InputModifiers.Control)) != 0;

        if (hit is GeometricShape && input.ClickCount >= 2 && !adds)
        {
            Editor.Select([hit.Id]);
            TextEditRequested?.Invoke(this, new TextEditTarget(hit.Id, TextEditPart.ShapeText));
            return;
        }

        if (hit is not null)
        {
            if (adds)
            {
                Editor.ToggleSelection(hit.Id);
                return;
            }

            if (!Editor.Selection.Contains(hit.Id))
            {
                Editor.Select([hit.Id]);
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
                PreviewHandleDrag(input);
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
                ContextTarget target = HitTester.ShapeAt(Editor.Document, world) is { } shape
                    ? new ContextTarget(ContextTargetKind.Shape, shape.Id, world)
                    : new ContextTarget(ContextTargetKind.Canvas, null, world);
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
                IReadOnlyList<string> inside = HitTester.ShapesIn(Editor.Document, world);
                Editor.Select(_marqueeAdds ? _gestureSelection.Union(inside) : inside);
                break;
        }

        End();
    }

    /// <summary>
    /// <c>Esc</c>: cancels the gesture under way, restoring the document; when there is none, clears
    /// the selection.
    /// </summary>
    public void Cancel()
    {
        if (_gesture == Gesture.None)
        {
            Editor.ClearSelection();
            return;
        }

        if (_gesture is Gesture.Moving or Gesture.Resizing or Gesture.Rotating)
        {
            Editor.CancelPreview();
        }

        End();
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
    /// the canvas, at the centre of the view.
    /// </summary>
    public void RequestContextMenu()
    {
        if (_gesture != Gesture.None)
        {
            return;
        }

        RaiseContextRequested(Editor.SelectedShapes is [{ } first, ..]
            ? new ContextTarget(ContextTargetKind.Shape, first.Id, first.Center)
            : new ContextTarget(ContextTargetKind.Canvas, null, Viewport.VisibleWorld.Center));
    }

    /// <summary>
    /// <c>F2</c>: asks to edit the text of the selected shape, when exactly one geometric shape is selected.
    /// </summary>
    /// <returns><see langword="true"/> when an edit was requested.</returns>
    public bool RequestTextEdit()
    {
        if (_gesture != Gesture.None || Editor.Selection.Count != 1 || Editor.SelectedShapes is not [GeometricShape shape])
        {
            return false;
        }

        TextEditRequested?.Invoke(this, new TextEditTarget(shape.Id, TextEditPart.ShapeText));

        return true;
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
        _handleShape = null;

        if (MarqueeScreen is not null)
        {
            MarqueeScreen = null;
            RaiseOverlayChanged();
        }

        UpdateCursor(_lastScreen);
    }

    private static CursorKind CursorFor(HandleKind handle) => handle switch
    {
        HandleKind.TopLeft or HandleKind.BottomRight => CursorKind.SizeNWSE,
        HandleKind.TopRight or HandleKind.BottomLeft => CursorKind.SizeNESW,
        HandleKind.Left or HandleKind.Right => CursorKind.SizeWE,
        HandleKind.Top or HandleKind.Bottom => CursorKind.SizeNS,
        _ => CursorKind.Cross,
    };

    // The shape whose handles show: the only element selected, a shape, not pinned.
    private Shape? HandleTarget()
    {
        if (Editor.Selection.Count != 1)
        {
            return null;
        }

        IReadOnlyList<Shape> selected = Editor.SelectedShapes;

        return selected.Count == 1 && !selected[0].Pinned ? selected[0] : null;
    }

    private void PressHandle(Shape shape, HandleKind handle, PointerInput input)
    {
        if (handle == HandleKind.Rotate && input.ClickCount >= 2)
        {
            Editor.ResetRotation();
            return;
        }

        Start(handle == HandleKind.Rotate ? Gesture.Rotating : Gesture.Resizing, input);
        _handle = handle;
        _handleShape = shape;

        // The pointer rarely lands on the handle's exact centre: the handle keeps that offset.
        Point2D handleScreen = SelectionHandles.For(shape, Viewport).First(position => position.Kind == handle).Screen;
        _handleGrabOffset = Viewport.ToWorld(handleScreen) - Viewport.ToWorld(input.Screen);

        SetCursor(CursorFor(handle));
        Editor.BeginPreview();
    }

    private void PreviewHandleDrag(PointerInput input)
    {
        if (_handleShape is not { } shape)
        {
            return;
        }

        Point2D world = Viewport.ToWorld(input.Screen) + _handleGrabOffset;
        Shape changed;

        if (_gesture == Gesture.Rotating)
        {
            changed = shape with { Rotation = RotateMath.Snap(RotateMath.AngleTo(shape.Center, world), input.Modifiers) };
        }
        else
        {
            bool keepAspect = input.Modifiers.HasFlag(InputModifiers.Shift)
                || ShapeCapabilities.GetResizeMode(shape) == ResizeMode.Uniform;
            Rect2D bounds = ResizeMath.Resize(shape, _handle, world, keepAspect);
            changed = shape with { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height };
        }

        Editor.Preview(document => DocumentEdits.ReplaceShape(document, changed));
    }

    private void RaiseContextRequested(ContextTarget target)
    {
        LastContextPoint = target.World;
        ContextRequested?.Invoke(this, target);
    }

    private bool PastThreshold(Point2D screen) => (screen - _pressScreen).Length > DragThreshold;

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

        if (HandleTarget() is { } target && SelectionHandles.HandleAt(SelectionHandles.For(target, Viewport), screen) is { } handle)
        {
            SetCursor(CursorFor(handle));
            return;
        }

        Shape? hit = HitTester.ShapeAt(Editor.Document, Viewport.ToWorld(screen));

        SetCursor(hit is { Pinned: false } && Editor.Selection.Contains(hit.Id) ? CursorKind.Move : CursorKind.Arrow);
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
