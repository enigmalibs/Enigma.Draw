using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Icons;
using Enigma.Icons.Phosphor;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// Describes a diagram as drawing calls, the same for the screen, a bitmap and SVG.
/// </summary>
public sealed class DiagramRenderer
{
    /// <summary>
    /// The size of the text on a shape.
    /// </summary>
    public const double ShapeFontSize = 13;

    /// <summary>
    /// The width of a shape's outline.
    /// </summary>
    public const double ShapeStrokeThickness = 1.5;

    /// <summary>
    /// The horizontal room kept free between a shape's text and its sides, on each side.
    /// </summary>
    public const double TextInset = 8;

    private static readonly TextStyle ShapeText = new(ShapeFontSize);

    private readonly ITextMeasurer _measurer;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramRenderer"/> class.
    /// </summary>
    /// <param name="measurer">Measures text.</param>
    public DiagramRenderer(ITextMeasurer measurer)
        => _measurer = measurer ?? throw new ArgumentNullException(nameof(measurer));

    /// <summary>
    /// Draws a diagram: its shapes in list order.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="surface">Where.</param>
    /// <param name="theme">The colours.</param>
    /// <param name="visibleWorld">The part of the world that is seen; a shape outside it is skipped.
    /// <see langword="null"/> draws everything.</param>
    public void Render(DiagramDocument document, IDrawingSurface surface, DiagramTheme theme, Rect2D? visibleWorld = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(theme);

        foreach (Shape shape in document.Shapes)
        {
            if (visibleWorld is { } visible && !ShapeBounds.WorldAabb(shape).Intersects(visible))
            {
                continue;
            }

            RenderShape(shape, surface, theme);
        }
    }

    // Phosphor's variant names, indexed by IconWeight.
    private static readonly string[] WeightNames = ["thin", "light", "regular", "bold", "fill", "duotone"];

    /// <summary>
    /// The colour an icon is drawn in: the theme's text colour by default, else the palette entry's outline.
    /// </summary>
    /// <param name="icon">The icon shape.</param>
    /// <param name="theme">The colours.</param>
    /// <returns>The colour.</returns>
    public static ColorValue IconColor(IconShape icon, DiagramTheme theme)
    {
        ArgumentNullException.ThrowIfNull(icon);
        ArgumentNullException.ThrowIfNull(theme);

        return icon.Color == ShapeColor.Default ? theme.Text : theme.Resolve(icon.Color).Stroke;
    }

    private static void RenderIcon(IconShape icon, IDrawingSurface surface, DiagramTheme theme)
    {
        ColorValue color = IconColor(icon, theme);
        string weight = (int)icon.Weight is >= 0 and < 6 ? WeightNames[(int)icon.Weight] : "regular";

        if (!PhosphorIconSet.Instance.TryGetGlyph(icon.Icon, weight, out IconGlyph? glyph) || glyph is null)
        {
            // An unknown icon: a dashed box where it would be, never an error.
            surface.PushTransform(ShapeBounds.LocalToWorld(icon));
            surface.DrawPath(
                new PathBuilder().Polygon(new(0, 0), new(icon.Width, 0), new(icon.Width, icon.Height), new(0, icon.Height)).Build(),
                null,
                new Stroke(color, ShapeStrokeThickness, StrokeDash.Dashed));
            surface.PopTransform();
            return;
        }

        IconViewBox box = glyph.ViewBox;
        surface.PushTransform(
            Matrix2D.CreateTranslation(-box.X, -box.Y)
            * Matrix2D.CreateScale(icon.Width / box.Width, icon.Height / box.Height)
            * ShapeBounds.LocalToWorld(icon));

        try
        {
            foreach (IconLayer layer in glyph.Layers)
            {
                if (layer.IsFilled)
                {
                    surface.DrawSvgPath(layer.PathData, color, layer.Opacity);
                }
            }
        }
        finally
        {
            surface.PopTransform();
        }
    }

    /// <summary>
    /// Draws one shape, in world coordinates; an unknown kind of shape draws nothing.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="surface">Where.</param>
    /// <param name="theme">The colours.</param>
    public void RenderShape(Shape shape, IDrawingSurface surface, DiagramTheme theme)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(theme);

        if (shape is IconShape icon)
        {
            RenderIcon(icon, surface, theme);
            return;
        }

        if (shape is not GeometricShape geometric)
        {
            return;
        }

        ShapeStyle style = theme.Resolve(geometric.Color);

        surface.PushTransform(ShapeBounds.LocalToWorld(geometric));

        try
        {
            ColorValue textColor = style.Text;

            if (geometric.Kind == ShapeKind.Text)
            {
                // A text shape is the text alone; a colour other than the default tints the text instead.
                if (geometric.Color != ShapeColor.Default)
                {
                    textColor = style.Stroke;
                }
            }
            else
            {
                surface.DrawPath(ShapeGeometry.Outline(geometric), style.Fill, new Stroke(style.Stroke, ShapeStrokeThickness));

                if (ShapeGeometry.Details(geometric) is { } details)
                {
                    surface.DrawPath(details, null, new Stroke(style.Stroke, ShapeStrokeThickness));
                }
            }

            DrawCentredText(surface, geometric.Text, new Rect2D(0, 0, geometric.Width, geometric.Height), ShapeText, textColor);
        }
        finally
        {
            surface.PopTransform();
        }
    }

    /// <summary>
    /// Lays text out in a box: wrapped to the box's width less the inset, each line centred, the block
    /// centred vertically.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="box">The box, in the surface's current coordinates.</param>
    /// <param name="style">How it is set.</param>
    /// <returns>The positioned lines.</returns>
    public IReadOnlyList<TextLine> LayoutCentred(string text, Rect2D box, TextStyle style)
    {
        IReadOnlyList<WrappedLine> lines = TextWrapper.Layout(text, Math.Max(0, box.Width - (2 * TextInset)), style, _measurer);

        if (lines.Count == 0)
        {
            return [];
        }

        double blockHeight = lines.Sum(line => line.Metrics.Height);
        double y = box.Y + ((box.Height - blockHeight) / 2);
        List<TextLine> positioned = new(lines.Count);

        foreach (WrappedLine line in lines)
        {
            double x = box.X + ((box.Width - line.Metrics.Width) / 2);
            positioned.Add(new TextLine(line.Text, new Point2D(x, y), line.Metrics.Baseline));
            y += line.Metrics.Height;
        }

        return positioned;
    }

    private void DrawCentredText(IDrawingSurface surface, string text, Rect2D box, TextStyle style, ColorValue color)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        foreach (TextLine line in LayoutCentred(text, box, style))
        {
            if (line.Text.Length > 0)
            {
                surface.DrawText(line, style, color);
            }
        }
    }
}
