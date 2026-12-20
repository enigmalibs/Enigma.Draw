using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;

namespace Enigma.Draw.Desktop.Controls;

/// <summary>
/// Draws one diagram, repainting whenever it changes or the theme does.
/// </summary>
public sealed class DiagramCanvas : Control
{
    /// <summary>
    /// Defines the <see cref="Session"/> property.
    /// </summary>
    public static readonly StyledProperty<DiagramSession?> SessionProperty =
        AvaloniaProperty.Register<DiagramCanvas, DiagramSession?>(nameof(Session));

    private DiagramSession? _subscribed;
    private bool _attached;

    static DiagramCanvas()
    {
        AffectsRender<DiagramCanvas>(SessionProperty);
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
    /// Gets the colours the diagram is drawn in now.
    /// </summary>
    public DiagramTheme DiagramTheme => DiagramThemes.From(ActualThemeVariant);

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

        session.Renderer.Render(
            session.Editor.Document,
            new AvaloniaDrawingSurface(context),
            theme,
            new Rect2D(0, 0, bounds.Width, bounds.Height));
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

        if (change.Property == SessionProperty && _attached)
        {
            Subscribe(Session);
        }
    }

    private void Subscribe(DiagramSession? session)
    {
        if (ReferenceEquals(_subscribed, session))
        {
            return;
        }

        _subscribed?.Editor.Changed -= OnDocumentChanged;
        _subscribed = session;
        _subscribed?.Editor.Changed += OnDocumentChanged;
    }

    private void OnDocumentChanged(object? sender, EventArgs e) => InvalidateVisual();
}
