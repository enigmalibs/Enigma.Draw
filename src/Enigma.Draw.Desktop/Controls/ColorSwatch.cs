using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;

namespace Enigma.Draw.Desktop.Controls;

/// <summary>
/// One palette colour, as the canvas draws it in the current theme: a disc in its fill ringed by its
/// stroke, with an accent ring when it is the current colour.
/// </summary>
public sealed class ColorSwatch : Control
{
    /// <summary>
    /// Defines the <see cref="Color"/> property.
    /// </summary>
    public static readonly StyledProperty<ShapeColor> ColorProperty =
        AvaloniaProperty.Register<ColorSwatch, ShapeColor>(nameof(Color));

    /// <summary>
    /// Defines the <see cref="IsCurrent"/> property.
    /// </summary>
    public static readonly StyledProperty<bool> IsCurrentProperty =
        AvaloniaProperty.Register<ColorSwatch, bool>(nameof(IsCurrent));

    /// <summary>The disc's diameter at the default size, in pixels.</summary>
    public const double DiscSize = 20;

    static ColorSwatch() => AffectsRender<ColorSwatch>(ColorProperty, IsCurrentProperty);

    /// <summary>
    /// Initializes a new instance of the <see cref="ColorSwatch"/> class.
    /// </summary>
    public ColorSwatch()
    {
        Width = DiscSize + 8;
        Height = DiscSize + 8;
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
    }

    /// <summary>
    /// Gets or sets the palette colour shown.
    /// </summary>
    public ShapeColor Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether it is the selection's colour.
    /// </summary>
    public bool IsCurrent
    {
        get => GetValue(IsCurrentProperty);
        set => SetValue(IsCurrentProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        DiagramTheme theme = DiagramThemes.From(ActualThemeVariant);
        ShapeStyle style = theme.Resolve(Color);
        Point centre = new(Bounds.Width / 2, Bounds.Height / 2);

        // The disc fills the control less the room the current ring needs: 20 px in the inspector's 28.
        double radius = Math.Max(2, (Math.Min(Bounds.Width, Bounds.Height) / 2) - 4);

        context.DrawEllipse(
            AvaloniaDrawingSurface.BrushOf(style.Fill),
            new ImmutablePen(AvaloniaDrawingSurface.BrushOf(style.Stroke), 1.5),
            centre,
            radius - 0.75,
            radius - 0.75);

        if (IsCurrent)
        {
            context.DrawEllipse(null, new ImmutablePen(AvaloniaDrawingSurface.BrushOf(theme.Accent), 2), centre, radius + 2.5, radius + 2.5);
        }
    }
}
