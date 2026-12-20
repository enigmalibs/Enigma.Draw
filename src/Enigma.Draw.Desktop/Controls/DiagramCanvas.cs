using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;

namespace Enigma.Draw.Desktop.Controls;

/// <summary>
/// Draws one diagram through its viewport, repainting whenever the diagram, the viewport or the theme
/// changes. The wheel and a middle-button drag move the viewport.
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

    private DiagramSession? _subscribed;
    private bool _attached;
    private Point? _panFrom;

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
        surface.PopTransform();

        DrawSelection(context, session, theme);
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
            EndPan();

            if (_attached)
            {
                Subscribe(Session);
            }
        }
        else if (change.Property == BoundsProperty)
        {
            UpdateViewportSize();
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

        if (Session is null || e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.MiddleButtonPressed)
        {
            return;
        }

        _panFrom = e.GetPosition(this);
        e.Pointer.Capture(this);
        Cursor = new Cursor(StandardCursorType.Hand);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_panFrom is not { } from || Session is not { } session)
        {
            return;
        }

        Point now = e.GetPosition(this);
        session.Viewport.PanBy(now.X - from.X, now.Y - from.Y);
        _panFrom = now;
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (_panFrom is not null && e.InitialPressMouseButton == MouseButton.Middle)
        {
            e.Pointer.Capture(null);
            EndPan();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        EndPan();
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
        ImmutablePen pen = new(AvaloniaDrawingSurface.BrushOf(theme.Accent), SelectionThickness);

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

            context.DrawGeometry(null, pen, outline);
        }
    }

    private static Point ToScreen(Viewport viewport, Point2D world)
    {
        Point2D screen = viewport.ToScreen(world);

        return new Point(screen.X, screen.Y);
    }

    private void EndPan()
    {
        if (_panFrom is null)
        {
            return;
        }

        _panFrom = null;
        Cursor = null;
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
        }

        _subscribed = session;

        if (session is not null)
        {
            session.Editor.Changed += OnSessionChanged;
            session.Viewport.Changed += OnSessionChanged;
            UpdateViewportSize();
        }
    }

    private void OnSessionChanged(object? sender, EventArgs e) => InvalidateVisual();
}
