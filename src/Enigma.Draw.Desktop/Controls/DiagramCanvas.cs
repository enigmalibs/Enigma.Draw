using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;

namespace Enigma.Draw.Desktop.Controls;

/// <summary>
/// Draws one diagram through its viewport, repainting whenever the diagram, the viewport or the theme
/// changes. The wheel moves the viewport; every other pointer and key event goes to the session's
/// <see cref="InteractionController"/>.
/// </summary>
public sealed class DiagramCanvas : Control
{
    /// <summary>
    /// Defines the <see cref="Session"/> property.
    /// </summary>
    public static readonly StyledProperty<DiagramSession?> SessionProperty =
        AvaloniaProperty.Register<DiagramCanvas, DiagramSession?>(nameof(Session));

    /// <summary>
    /// Defines the <see cref="ShowGrid"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> ShowGridProperty =
        AvaloniaProperty.Register<DiagramCanvas, bool>(nameof(ShowGrid), defaultValue: true);

    /// <summary>
    /// Defines the <see cref="ShowConnectionHandles"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> ShowConnectionHandlesProperty =
        AvaloniaProperty.Register<DiagramCanvas, bool>(nameof(ShowConnectionHandles), defaultValue: true);

    /// <summary>The world distance between grid dots at 100 %.</summary>
    public const double GridSpacing = 20;

    /// <summary>The smallest screen distance between grid dots; closer, the spacing doubles.</summary>
    public const double MinGridScreenSpacing = 10;

    /// <summary>The screen size of a grid dot.</summary>
    public const double GridDotSize = 1.5;

    /// <summary>How far one wheel notch pans, in pixels.</summary>
    public const double WheelPanStep = 48;

    /// <summary>The zoom factor of one wheel notch.</summary>
    public const double WheelZoomFactor = 1.1;

    /// <summary>The width of a selected shape's outline, in pixels.</summary>
    public const double SelectionThickness = 1;

    /// <summary>The size of the pin badge drawn by a selected pinned shape, in pixels.</summary>
    public const double PinBadgeSize = 12;

    // Phosphor artwork is drawn on a 256-unit grid.
    private const double IconGrid = 256;

    private static readonly Lazy<Geometry> PinGlyph = new(() =>
        PhosphorIconSet.Instance.GetGlyph(PhosphorIcon.PushPin, PhosphorWeight.Fill).ToGeometry());

    private static readonly ImmutableDashStyle PinnedDash = new([4, 3], 0);

    /// <summary>The side of a resize handle, in pixels.</summary>
    public const double HandleSize = 8;

    /// <summary>The opacity of the rubber band's fill.</summary>
    public const double MarqueeFillOpacity = 0.12;

    /// <summary>The diameter of a classifier's "+" handle, in pixels.</summary>
    public const double AddHandleSize = 16;

    /// <summary>The radius of a connection handle, in pixels.</summary>
    public const double ConnectionHandleRadius = 5;

    /// <summary>The width of the outline of the shape a dragged connector end would attach to, in pixels.</summary>
    public const double TargetOutlineThickness = 2;

    /// <summary>The opacity of the shape that follows the pointer while one is being placed.</summary>
    public const double GhostOpacity = 0.5;

    /// <summary>How far, in pixels, a selected connector's halo reaches beyond each side of its line.</summary>
    public const double ConnectorHaloWidth = 1;

    private static readonly ConcurrentDictionary<CursorKind, Cursor> Cursors = new();

    private DiagramSession? _subscribed;
    private bool _attached;

    static DiagramCanvas()
    {
        AffectsRender<DiagramCanvas>(SessionProperty, ShowGridProperty);
        FocusableProperty.OverrideDefaultValue<DiagramCanvas>(true);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramCanvas"/> class.
    /// </summary>
    public DiagramCanvas()
    {
        ClipToBounds = true;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    /// <summary>
    /// Gets or sets the diagram shown.
    /// </summary>
    public DiagramSession? Session
    {
        get => GetValue(SessionProperty);
        set => SetValue(SessionProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the dot grid is drawn.
    /// </summary>
    public bool ShowGrid
    {
        get => GetValue(ShowGridProperty);
        set => SetValue(ShowGridProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether connection handles appear around the shape under the
    /// pointer; passed on to the session's controller.
    /// </summary>
    public bool ShowConnectionHandles
    {
        get => GetValue(ShowConnectionHandlesProperty);
        set => SetValue(ShowConnectionHandlesProperty, value);
    }

    /// <summary>
    /// Gets the colours the diagram is drawn in now.
    /// </summary>
    public DiagramTheme DiagramTheme => DiagramThemes.From(ActualThemeVariant);

    /// <summary>
    /// The world spacing of the grid's dots at a zoom: 20, doubled until the dots are at least 10
    /// pixels apart.
    /// </summary>
    /// <param name="zoom">The zoom.</param>
    /// <returns>The spacing, in world units.</returns>
    public static double GridSpacingAt(double zoom)
    {
        double spacing = GridSpacing;

        while (spacing * zoom < MinGridScreenSpacing)
        {
            spacing *= 2;
        }

        return spacing;
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        DiagramTheme theme = DiagramTheme;
        Rect bounds = new(Bounds.Size);

        context.FillRectangle(AvaloniaDrawingSurface.BrushOf(theme.CanvasBackground), bounds);

        if (Session is not { } session)
        {
            return;
        }

        Viewport viewport = session.Viewport;

        if (ShowGrid)
        {
            DrawGrid(context, viewport, theme);
        }

        AvaloniaDrawingSurface surface = new(context);
        surface.PushTransform(viewport.WorldToScreen);
        session.Renderer.Render(session.Editor.Document, surface, theme, viewport.VisibleWorld);

        if (session.Interaction.PreviewConnector is { } preview)
        {
            session.Renderer.RenderConnector(preview, session.Editor.Document, surface, theme);
        }

        if (session.Interaction.PlacementGhost is { } ghost)
        {
            using (context.PushOpacity(GhostOpacity))
            {
                session.Renderer.RenderShape(ghost, surface, theme);
            }
        }

        surface.PopTransform();

        DrawConnectorSelection(context, session, theme);

        DrawSelection(context, session, theme);

        DrawTargetOutline(context, session, theme);

        DrawHandles(context, session, theme);

        DrawConnectionHandles(context, session, theme);

        DrawEndHandles(context, session, theme);

        if (session.Interaction.MarqueeScreen is { } band)
        {
            DrawMarquee(context, band, theme);
        }
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        Subscribe(Session);
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        Subscribe(null);
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SessionProperty)
        {
            // The tab left keeps neither a gesture nor a creation mode.
            if (change.OldValue is DiagramSession previous)
            {
                if (previous.Interaction.IsBusy)
                {
                    previous.Interaction.Cancel();
                }

                previous.Interaction.CancelTool();
            }

            if (_attached)
            {
                Subscribe(Session);
            }
        }
        else if (change.Property == BoundsProperty)
        {
            UpdateViewportSize();
        }
        else if (change.Property == ShowConnectionHandlesProperty && Session is { } session)
        {
            session.Interaction.ConnectionHandlesEnabled = ShowConnectionHandles;
        }
    }

    /// <inheritdoc />
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        if (Session is not { } session)
        {
            return;
        }

        Viewport viewport = session.Viewport;
        Point pointer = e.GetPosition(this);

        if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            viewport.ZoomAt(new Point2D(pointer.X, pointer.Y), viewport.Zoom * Math.Pow(WheelZoomFactor, e.Delta.Y));
        }
        else if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            viewport.PanBy(WheelPanStep * e.Delta.Y, 0);
        }
        else
        {
            viewport.PanBy(WheelPanStep * e.Delta.X, WheelPanStep * e.Delta.Y);
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (Session is not { } session)
        {
            return;
        }

        PointerPoint point = e.GetCurrentPoint(this);
        PointerButton button = point.Properties.PointerUpdateKind switch
        {
            PointerUpdateKind.LeftButtonPressed => PointerButton.Left,
            PointerUpdateKind.MiddleButtonPressed => PointerButton.Middle,
            PointerUpdateKind.RightButtonPressed => PointerButton.Right,
            _ => PointerButton.None,
        };

        if (button == PointerButton.None)
        {
            return;
        }

        Focus();
        session.Interaction.OnPointerPressed(new PointerInput(ToPoint2D(point.Position), button, ToModifiers(e.KeyModifiers), e.ClickCount));

        // The secondary button is left unhandled, so a context menu still opens on its release.
        if (button != PointerButton.Right)
        {
            e.Pointer.Capture(this);
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        Session?.Interaction.OnPointerMoved(new PointerInput(ToPoint2D(e.GetPosition(this)), PointerButton.None, ToModifiers(e.KeyModifiers)));
    }

    /// <inheritdoc />
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);

        Session?.Interaction.OnPointerExited();
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (Session is not { } session)
        {
            return;
        }

        PointerButton button = e.InitialPressMouseButton switch
        {
            MouseButton.Left => PointerButton.Left,
            MouseButton.Middle => PointerButton.Middle,
            MouseButton.Right => PointerButton.Right,
            _ => PointerButton.None,
        };

        session.Interaction.OnPointerReleased(new PointerInput(ToPoint2D(e.GetPosition(this)), button, ToModifiers(e.KeyModifiers)));

        if (button != PointerButton.Right)
        {
            if (ReferenceEquals(e.Pointer.Captured, this))
            {
                e.Pointer.Capture(null);
            }

            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        // Losing the pointer mid-gesture (another window took it) aborts the gesture.
        if (Session?.Interaction is { IsBusy: true } interaction)
        {
            interaction.Cancel();
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled || Session is not { } session)
        {
            return;
        }

        InputModifiers modifiers = ToModifiers(e.KeyModifiers);

        switch (e.Key)
        {
            case Key.Left:
                session.Interaction.Nudge(NudgeDirection.Left, modifiers);
                break;
            case Key.Right:
                session.Interaction.Nudge(NudgeDirection.Right, modifiers);
                break;
            case Key.Up:
                session.Interaction.Nudge(NudgeDirection.Up, modifiers);
                break;
            case Key.Down:
                session.Interaction.Nudge(NudgeDirection.Down, modifiers);
                break;
            case Key.Delete or Key.Back:
                if (!session.Interaction.IsBusy)
                {
                    session.Editor.DeleteSelection();
                }

                break;
            case Key.Escape:
                session.Interaction.Cancel();
                break;
            case Key.Space:
                session.Interaction.IsPanKeyDown = true;
                break;
            case Key.F2:
                session.Interaction.RequestTextEdit();
                break;
            case Key.Apps:
            case Key.F10 when e.KeyModifiers == KeyModifiers.Shift:
                session.Interaction.RequestContextMenu();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);

        if (e.Key == Key.Space && Session is { } session)
        {
            session.Interaction.IsPanKeyDown = false;
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);

        // A Space released while another control had the focus never reaches here.
        if (Session is { } session)
        {
            session.Interaction.IsPanKeyDown = false;
        }
    }

    private static Point2D ToPoint2D(Point point) => new(point.X, point.Y);

    private static InputModifiers ToModifiers(KeyModifiers modifiers)
    {
        InputModifiers result = InputModifiers.None;

        if (modifiers.HasFlag(KeyModifiers.Shift))
        {
            result |= InputModifiers.Shift;
        }

        // Command on macOS plays the part of Control.
        if (modifiers.HasFlag(KeyModifiers.Control) || modifiers.HasFlag(KeyModifiers.Meta))
        {
            result |= InputModifiers.Control;
        }

        if (modifiers.HasFlag(KeyModifiers.Alt))
        {
            result |= InputModifiers.Alt;
        }

        return result;
    }

    private static Cursor CursorOf(CursorKind kind)
        => Cursors.GetOrAdd(kind, key => new Cursor(key switch
        {
            CursorKind.Move => StandardCursorType.SizeAll,
            CursorKind.Hand => StandardCursorType.Hand,
            CursorKind.Cross => StandardCursorType.Cross,
            CursorKind.SizeWE => StandardCursorType.SizeWestEast,
            CursorKind.SizeNS => StandardCursorType.SizeNorthSouth,
            CursorKind.SizeNWSE => StandardCursorType.TopLeftCorner,
            CursorKind.SizeNESW => StandardCursorType.TopRightCorner,
            _ => StandardCursorType.Arrow,
        }));

    private static void DrawHandles(DrawingContext context, DiagramSession session, DiagramTheme theme)
    {
        IReadOnlyList<HandlePosition> handles = session.Interaction.Handles;

        if (handles.Count == 0)
        {
            return;
        }

        IImmutableBrush fill = AvaloniaDrawingSurface.BrushOf(theme.CanvasBackground);
        ImmutablePen pen = new(AvaloniaDrawingSurface.BrushOf(theme.Accent), 1);
        double half = HandleSize / 2;

        // The rotate handle first, so the box handles are drawn over its stem.
        foreach (HandlePosition handle in handles.OrderBy(handle => handle.Kind != HandleKind.Rotate))
        {
            Point at = new(handle.Screen.X, handle.Screen.Y);

            if (handle.Kind is HandleKind.AddAttribute or HandleKind.AddOperation or HandleKind.AddLiteral)
            {
                // A "+" in a circle: adds a row to the compartment beside it.
                double radius = AddHandleSize / 2;
                double arm = radius / 2;
                context.DrawEllipse(fill, pen, at, radius, radius);
                context.DrawLine(pen, new Point(at.X - arm, at.Y), new Point(at.X + arm, at.Y));
                context.DrawLine(pen, new Point(at.X, at.Y - arm), new Point(at.X, at.Y + arm));
            }
            else if (handle.Kind == HandleKind.Rotate)
            {
                // Joined to the middle of the top edge, which the Top handle marks when it is offered.
                Shape shape = session.Editor.SelectedShapes[0];
                Point2D topCentre = session.Viewport.ToScreen(ShapeBounds.LocalToWorld(shape).Transform(new Point2D(shape.Width / 2, 0)));
                context.DrawLine(pen, new Point(topCentre.X, topCentre.Y), at);
                context.DrawEllipse(fill, pen, at, half, half);
            }
            else
            {
                context.DrawRectangle(fill, pen, new Rect(at.X - half, at.Y - half, HandleSize, HandleSize));
            }
        }
    }

    // A halo around each selected connector's line, then the connector again on top of it.
    private static void DrawConnectorSelection(DrawingContext context, DiagramSession session, DiagramTheme theme)
    {
        IReadOnlyList<Connector> connectors = session.Editor.SelectedConnectors;

        if (connectors.Count == 0)
        {
            return;
        }

        Viewport viewport = session.Viewport;
        DiagramDocument document = session.Editor.Document;
        ImmutablePen halo = new(
            AvaloniaDrawingSurface.BrushOf(theme.Accent),
            (DiagramRenderer.ShapeStrokeThickness * viewport.Zoom) + (2 * ConnectorHaloWidth),
            lineCap: PenLineCap.Round,
            lineJoin: PenLineJoin.Round);
        AvaloniaDrawingSurface surface = new(context);

        foreach (Connector connector in connectors)
        {
            if (!ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route))
            {
                continue;
            }

            StreamGeometry line = new();

            using (StreamGeometryContext figure = line.Open())
            {
                IReadOnlyList<Point2D> points = route.Flatten();
                figure.BeginFigure(ToScreen(viewport, points[0]), isFilled: false);

                for (int i = 1; i < points.Count; i++)
                {
                    figure.LineTo(ToScreen(viewport, points[i]));
                }

                figure.EndFigure(false);
            }

            context.DrawGeometry(null, halo, line);

            surface.PushTransform(viewport.WorldToScreen);
            session.Renderer.RenderConnector(connector, document, surface, theme);
            surface.PopTransform();
        }
    }

    private static void DrawTargetOutline(DrawingContext context, DiagramSession session, DiagramTheme theme)
    {
        if (session.Interaction.TargetShapeId is not { } id
            || session.Editor.Document.Shapes.FirstOrDefault(shape => shape.Id == id) is not { } shape)
        {
            return;
        }

        StreamGeometry outline = new();

        using (StreamGeometryContext figure = outline.Open())
        {
            IReadOnlyList<Point2D> corners = ShapeBounds.WorldCorners(shape);
            figure.BeginFigure(ToScreen(session.Viewport, corners[0]), isFilled: false);

            for (int i = 1; i < corners.Count; i++)
            {
                figure.LineTo(ToScreen(session.Viewport, corners[i]));
            }

            figure.EndFigure(true);
        }

        context.DrawGeometry(null, new ImmutablePen(AvaloniaDrawingSurface.BrushOf(theme.Accent), TargetOutlineThickness), outline);
    }

    private static void DrawConnectionHandles(DrawingContext context, DiagramSession session, DiagramTheme theme)
    {
        IReadOnlyList<ConnectionHandle> handles = session.Interaction.VisibleConnectionHandles;

        if (handles.Count == 0)
        {
            return;
        }

        IImmutableBrush fill = AvaloniaDrawingSurface.BrushOf(theme.Accent);
        ImmutablePen pen = new(AvaloniaDrawingSurface.BrushOf(theme.CanvasBackground), 1);

        foreach (ConnectionHandle handle in handles)
        {
            context.DrawEllipse(fill, pen, new Point(handle.Screen.X, handle.Screen.Y), ConnectionHandleRadius, ConnectionHandleRadius);
        }
    }

    private static void DrawEndHandles(DrawingContext context, DiagramSession session, DiagramTheme theme)
    {
        IReadOnlyList<ConnectorEndHandle> handles = session.Interaction.EndHandles;

        if (handles.Count == 0)
        {
            return;
        }

        IImmutableBrush fill = AvaloniaDrawingSurface.BrushOf(theme.CanvasBackground);
        ImmutablePen pen = new(AvaloniaDrawingSurface.BrushOf(theme.Accent), 1);
        double half = HandleSize / 2;

        foreach (ConnectorEndHandle handle in handles)
        {
            context.DrawEllipse(fill, pen, new Point(handle.Screen.X, handle.Screen.Y), half, half);
        }
    }

    private static void DrawMarquee(DrawingContext context, Rect2D band, DiagramTheme theme)
    {
        Rect rect = new(band.X, band.Y, band.Width, band.Height);
        ImmutablePen pen = new(AvaloniaDrawingSurface.BrushOf(theme.Accent), 1);

        context.DrawRectangle(AvaloniaDrawingSurface.BrushOf(theme.Accent, MarqueeFillOpacity), pen, rect);
    }

    private static void DrawGrid(DrawingContext context, Viewport viewport, DiagramTheme theme)
    {
        double spacing = GridSpacingAt(viewport.Zoom);
        Rect2D visible = viewport.VisibleWorld;
        double half = GridDotSize / 2;

        // One geometry for every dot: a single draw call, whatever the zoom.
        StreamGeometry dots = new();

        using (StreamGeometryContext figure = dots.Open())
        {
            for (double x = Math.Floor(visible.X / spacing) * spacing; x <= visible.Right; x += spacing)
            {
                for (double y = Math.Floor(visible.Y / spacing) * spacing; y <= visible.Bottom; y += spacing)
                {
                    Point2D at = viewport.ToScreen(new Point2D(x, y));
                    figure.BeginFigure(new Point(at.X - half, at.Y - half), isFilled: true);
                    figure.LineTo(new Point(at.X + half, at.Y - half));
                    figure.LineTo(new Point(at.X + half, at.Y + half));
                    figure.LineTo(new Point(at.X - half, at.Y + half));
                    figure.EndFigure(true);
                }
            }
        }

        context.DrawGeometry(AvaloniaDrawingSurface.BrushOf(theme.GridDot), null, dots);
    }

    // In screen space, so the outline stays one pixel wide at every zoom; never exported.
    private static void DrawSelection(DrawingContext context, DiagramSession session, DiagramTheme theme)
    {
        if (session.Editor.Selection.IsEmpty)
        {
            return;
        }

        Viewport viewport = session.Viewport;
        IImmutableBrush accent = AvaloniaDrawingSurface.BrushOf(theme.Accent);
        ImmutablePen pen = new(accent, SelectionThickness);
        ImmutablePen pinnedPen = new(accent, SelectionThickness, PinnedDash);

        foreach (Shape shape in session.Editor.SelectedShapes)
        {
            StreamGeometry outline = new();

            using (StreamGeometryContext figure = outline.Open())
            {
                IReadOnlyList<Point2D> corners = ShapeBounds.WorldCorners(shape);
                figure.BeginFigure(ToScreen(viewport, corners[0]), isFilled: false);

                for (int i = 1; i < corners.Count; i++)
                {
                    figure.LineTo(ToScreen(viewport, corners[i]));
                }

                figure.EndFigure(true);
            }

            context.DrawGeometry(null, shape.Pinned ? pinnedPen : pen, outline);

            if (shape.Pinned)
            {
                DrawPinBadge(context, viewport, shape, accent);
            }
        }
    }

    // Just outside the top-right corner of the shape's box, so it never covers the shape.
    private static void DrawPinBadge(DrawingContext context, Viewport viewport, Shape shape, IBrush accent)
    {
        Rect2D box = ShapeBounds.WorldAabb(shape);
        Point corner = ToScreen(viewport, new Point2D(box.Right, box.Top));
        double scale = PinBadgeSize / IconGrid;

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(corner.X + 2, corner.Y - PinBadgeSize - 2)))
        {
            context.DrawGeometry(accent, null, PinGlyph.Value);
        }
    }

    private static Point ToScreen(Viewport viewport, Point2D world)
    {
        Point2D screen = viewport.ToScreen(world);

        return new Point(screen.X, screen.Y);
    }

    private void UpdateViewportSize()
    {
        if (Session is { } session)
        {
            session.Viewport.Size = new Size2D(Bounds.Width, Bounds.Height);
        }
    }

    private void Subscribe(DiagramSession? session)
    {
        if (ReferenceEquals(_subscribed, session))
        {
            return;
        }

        if (_subscribed is { } previous)
        {
            previous.Editor.Changed -= OnSessionChanged;
            previous.Viewport.Changed -= OnSessionChanged;
            previous.Interaction.OverlayChanged -= OnOverlayChanged;
        }

        _subscribed = session;

        if (session is not null)
        {
            session.Editor.Changed += OnSessionChanged;
            session.Viewport.Changed += OnSessionChanged;
            session.Interaction.OverlayChanged += OnOverlayChanged;
            session.Interaction.ConnectionHandlesEnabled = ShowConnectionHandles;
            UpdateViewportSize();
        }

        Cursor = session is null ? null : CursorOf(session.Interaction.Cursor);
    }

    private void OnSessionChanged(object? sender, EventArgs e) => InvalidateVisual();

    private void OnOverlayChanged(object? sender, EventArgs e)
    {
        if (Session is { } session)
        {
            Cursor = CursorOf(session.Interaction.Cursor);
        }

        InvalidateVisual();
    }
}
