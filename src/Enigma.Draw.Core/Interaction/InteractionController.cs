using System;
using System.Collections.Generic;
using System.Collections.Immutable;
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
    private ImmutableHashSet<string> _gestureSelection = [];
    private bool _marqueeAdds;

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

    private enum Gesture
    {
        None,
        Pan,
        PressedOnShape,
        Moving,
        Marquee,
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

        Shape? hit = HitTester.ShapeAt(Editor.Document, Viewport.ToWorld(input.Screen));

        if (input.Button == PointerButton.Right)
        {
            if (hit is not null && !Editor.Selection.Contains(hit.Id))
            {
                Editor.Select([hit.Id]);
            }

            return;
        }

        if (input.Button != PointerButton.Left)
        {
            return;
        }

        bool adds = (input.Modifiers & (InputModifiers.Shift | InputModifiers.Control)) != 0;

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

        if (_gesture == Gesture.None || input.Button != _gestureButton)
        {
            return;
        }

        switch (_gesture)
        {
            case Gesture.Moving:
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

        if (_gesture == Gesture.Moving)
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

        if (MarqueeScreen is not null)
        {
            MarqueeScreen = null;
            RaiseOverlayChanged();
        }

        UpdateCursor(_lastScreen);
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
