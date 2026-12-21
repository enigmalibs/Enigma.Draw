using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;

namespace Enigma.Draw.Desktop.Controls;

/// <summary>
/// A shape drawn small, scaled uniformly into the control, in the current theme's preview colours
/// (<see cref="DiagramTheme.ForIcons"/>) with lines <see cref="IconStrokeThickness"/> wide whatever the
/// scale, so it reads like an icon. A text shape is shown as a "T".
/// </summary>
public sealed class ShapeThumbnail : Control
{
    /// <summary>
    /// Defines the <see cref="Shape"/> property.
    /// </summary>
    public static readonly StyledProperty<Shape?> ShapeProperty =
        AvaloniaProperty.Register<ShapeThumbnail, Shape?>(nameof(Shape));

    /// <summary>The room kept free around the shape, in pixels.</summary>
    public const double Padding = 4;

    /// <summary>The width of a preview's lines on screen, in pixels, for shapes and connectors alike.</summary>
    public const double IconStrokeThickness = 1.25;

    /// <summary>
    /// A renderer whose lines are <see cref="IconStrokeThickness"/> wide on screen once scaled.
    /// </summary>
    /// <param name="scale">How much the preview is scaled.</param>
    /// <returns>The renderer.</returns>
    internal static DiagramRenderer RendererFor(double scale)
        => new(ApproximateTextMeasurer.Instance) { StrokeThickness = scale > 0 ? IconStrokeThickness / scale : DiagramRenderer.ShapeStrokeThickness };

    static ShapeThumbnail() => AffectsRender<ShapeThumbnail>(ShapeProperty);

    /// <summary>
    /// Initializes a new instance of the <see cref="ShapeThumbnail"/> class.
    /// </summary>
    public ShapeThumbnail() => ActualThemeVariantChanged += (_, _) => InvalidateVisual();

    /// <summary>
    /// Gets or sets the shape drawn.
    /// </summary>
    public Shape? Shape
    {
        get => GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Shape is not { Width: > 0, Height: > 0 } shape)
        {
            return;
        }

        DiagramTheme theme = DiagramThemes.From(ActualThemeVariant).ForIcons();
        double width = Math.Max(0, Bounds.Width - (2 * Padding));
        double height = Math.Max(0, Bounds.Height - (2 * Padding));

        if (shape is GeometricShape { Kind: ShapeKind.Text })
        {
            using TextLayout letter = new("T", new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold), Math.Min(width, height) * 0.8, AvaloniaDrawingSurface.BrushOf(theme.Text));
            letter.Draw(context, new Point((Bounds.Width - letter.Width) / 2, (Bounds.Height - letter.Height) / 2));
            return;
        }

        double scale = Math.Min(width / shape.Width, height / shape.Height);
        Shape placed = shape is GeometricShape geometric
            ? geometric with { X = 0, Y = 0, Rotation = 0, Text = string.Empty }
            : shape with { X = 0, Y = 0, Rotation = 0 };

        double offsetX = (Bounds.Width - (shape.Width * scale)) / 2;
        double offsetY = (Bounds.Height - (shape.Height * scale)) / 2;

        AvaloniaDrawingSurface surface = new(context);
        surface.PushTransform(Matrix2D.CreateScale(scale, scale) * Matrix2D.CreateTranslation(offsetX, offsetY));
        RendererFor(scale).RenderShape(placed, surface, theme);
        surface.PopTransform();
    }
}
