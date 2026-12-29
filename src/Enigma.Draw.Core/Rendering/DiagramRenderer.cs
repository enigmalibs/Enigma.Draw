using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;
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
    public const double ShapeFontSize = GeometricShape.DefaultFontSize;

    /// <summary>
    /// The width of a shape's outline.
    /// </summary>
    public const double ShapeStrokeThickness = 1.5;

    /// <summary>
    /// The width of the lines between a UML classifier's compartments at the default stroke: half its
    /// outline's, so the box reads as one shape. They stay at half of <see cref="StrokeThickness"/>.
    /// </summary>
    public const double UmlSeparatorThickness = ShapeStrokeThickness / 2;

    /// <summary>
    /// The horizontal room kept free between a shape's text and its sides, on each side.
    /// </summary>
    public const double TextInset = 8;

    /// <summary>The size of a connector's middle label.</summary>
    public const double ConnectorLabelFontSize = 12;

    /// <summary>The size of a connector's end labels.</summary>
    public const double ConnectorEndLabelFontSize = 11;

    /// <summary>How far an end label sits from the line, to the left of the direction of travel.</summary>
    public const double EndLabelOffset = 12;

    // The space around a middle label's background.
    private const double LabelPadding = 3;

    private static readonly TextStyle MiddleLabel = new(ConnectorLabelFontSize);
    private static readonly TextStyle EndLabel = new(ConnectorEndLabelFontSize);

    private readonly ITextMeasurer _measurer;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramRenderer"/> class.
    /// </summary>
    /// <param name="measurer">Measures text.</param>
    public DiagramRenderer(ITextMeasurer measurer)
        => _measurer = measurer ?? throw new ArgumentNullException(nameof(measurer));

    /// <summary>
    /// Gets the width of every line drawn — outlines, details, connectors and their ends — in world
    /// units; <see cref="ShapeStrokeThickness"/> unless a small preview keeps its lines a constant width
    /// on screen.
    /// </summary>
    public double StrokeThickness { get; init; } = ShapeStrokeThickness;

    /// <summary>
    /// Draws a diagram: its shapes in list order.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="surface">Where.</param>
    /// <param name="theme">The colours.</param>
    /// <param name="visibleWorld">The part of the world that is seen; a shape outside it is skipped.
    /// <see langword="null"/> draws everything.</param>
    /// <param name="highlight">Connectors drawn in another colour, in place; <see langword="null"/> for none.</param>
    public void Render(
        DiagramDocument document,
        IDrawingSurface surface,
        DiagramTheme theme,
        Rect2D? visibleWorld = null,
        ConnectorHighlight? highlight = null)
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

        // Connectors go above every shape.
        foreach (Connector connector in document.Connectors)
        {
            if (!ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route)
                || (visibleWorld is { } visible && !route.Bounds.Inflate(20).Intersects(visible)))
            {
                continue;
            }

            ColorValue? color = highlight is { } marked && marked.Ids.Contains(connector.Id) ? marked.Color : null;
            DrawConnector(connector, route, surface, theme, color);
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

    private void RenderIcon(IconShape icon, IDrawingSurface surface, DiagramTheme theme)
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
                new Stroke(color, StrokeThickness, StrokeDash.Dashed));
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

    // The box, a thinner line across the top of every compartment but the name block, then each row.
    private void RenderClassifier(UmlClassifierShape classifier, IDrawingSurface surface, DiagramTheme theme)
    {
        ShapeStyle style = theme.Resolve(classifier.Color);
        UmlLayout layout = UmlClassifierLayout.Compute(classifier, _measurer);
        Stroke stroke = new(style.Stroke, StrokeThickness);
        Stroke separator = new(style.Stroke, StrokeThickness / 2);
        double width = classifier.Width;

        surface.PushTransform(ShapeBounds.LocalToWorld(classifier));

        try
        {
            surface.DrawPath(new PathBuilder().Polygon(new(0, 0), new(width, 0), new(width, classifier.Height), new(0, classifier.Height)).Build(), style.Fill, stroke);

            foreach (UmlCompartment compartment in layout.Compartments.Skip(1))
            {
                surface.DrawPath(new PathBuilder().MoveTo(0, compartment.Bounds.Y).LineTo(width, compartment.Bounds.Y).Build(), null, separator);
            }

            foreach (UmlRow row in layout.Rows)
            {
                if (row.Text.Length == 0)
                {
                    continue;
                }

                TextMetrics metrics = _measurer.Measure(row.Text, row.Style);
                double x = row.Centered ? (width - metrics.Width) / 2 : layout.PaddingX;
                double y = row.Bounds.Y + ((row.Bounds.Height - metrics.Height) / 2);
                surface.DrawText(new TextLine(row.Text, new Point2D(x, y), metrics.Baseline), row.Style, theme.Text);
            }
        }
        finally
        {
            surface.PopTransform();
        }
    }

    /// <summary>
    /// Draws one connector, in world coordinates; nothing when it has no route.
    /// </summary>
    /// <param name="connector">The connector.</param>
    /// <param name="document">The document holding the shapes it is attached to.</param>
    /// <param name="surface">Where.</param>
    /// <param name="theme">The colours.</param>
    /// <param name="color">The colour of its line and line ends instead of its own; <see langword="null"/> keeps its own.</param>
    public void RenderConnector(Connector connector, DiagramDocument document, IDrawingSurface surface, DiagramTheme theme, ColorValue? color = null)
    {
        ArgumentNullException.ThrowIfNull(connector);
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(theme);

        if (ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route))
        {
            DrawConnector(connector, route, surface, theme, color);
        }
    }

    private void DrawConnector(Connector connector, ConnectorRoute route, IDrawingSurface surface, DiagramTheme theme, ColorValue? highlight)
    {
        ColorValue color = highlight ?? theme.ConnectorColor(connector.Color);
        ConnectorAppearance appearance = ConnectorAppearance.For(connector.Kind);
        Stroke solid = new(color, StrokeThickness);

        // Each cap sits at its end, along the direction of travel into it; the line stops at its base.
        Point2D intoEnd = route.TangentAt(1);
        Point2D intoStart = -route.TangentAt(0);
        (PathData? targetCap, bool targetFilled, double targetInset) = ConnectorCaps.Build(appearance.TargetCap, route.End, intoEnd);
        (PathData? sourceCap, bool sourceFilled, double sourceInset) = ConnectorCaps.Build(appearance.SourceCap, route.Start, intoStart);
        Point2D endShift = intoEnd * -targetInset;
        Point2D startShift = intoStart * -sourceInset;

        PathBuilder line = new PathBuilder().MoveTo(route.Start + startShift);
        PathData path = route.IsBezier
            ? line.CubicTo(route.Control1 + startShift, route.Control2 + endShift, route.End + endShift).Build()
            : line.LineTo(route.End + endShift).Build();

        surface.DrawPath(path, null, new Stroke(color, StrokeThickness, appearance.Dash));

        if (sourceCap is not null)
        {
            surface.DrawPath(sourceCap, sourceFilled ? color : null, solid);
        }

        if (targetCap is not null)
        {
            surface.DrawPath(targetCap, targetFilled ? color : null, solid);
        }

        if (!string.IsNullOrEmpty(connector.Label))
        {
            DrawLabel(surface, connector.Label, route.PointAt(0.5), MiddleLabel, theme.Text, theme.CanvasBackground);
        }

        if (!string.IsNullOrEmpty(connector.SourceLabel))
        {
            DrawLabel(surface, connector.SourceLabel, EndLabelPoint(route, 0.15), EndLabel, theme.Text, null);
        }

        if (!string.IsNullOrEmpty(connector.TargetLabel))
        {
            DrawLabel(surface, connector.TargetLabel, EndLabelPoint(route, 0.85), EndLabel, theme.Text, null);
        }
    }

    /// <summary>
    /// The boxes a connector's labels take, as they are drawn — the middle one with its background.
    /// </summary>
    /// <param name="connector">The connector.</param>
    /// <param name="route">Its route.</param>
    /// <param name="measurer">Measures the labels.</param>
    /// <returns>One box per non-empty label.</returns>
    internal static IEnumerable<Rect2D> LabelBounds(Connector connector, ConnectorRoute route, ITextMeasurer measurer)
    {
        if (!string.IsNullOrEmpty(connector.Label))
        {
            yield return LabelBox(connector.Label, route.PointAt(0.5), MiddleLabel, measurer).Inflate(LabelPadding);
        }

        if (!string.IsNullOrEmpty(connector.SourceLabel))
        {
            yield return LabelBox(connector.SourceLabel, EndLabelPoint(route, 0.15), EndLabel, measurer);
        }

        if (!string.IsNullOrEmpty(connector.TargetLabel))
        {
            yield return LabelBox(connector.TargetLabel, EndLabelPoint(route, 0.85), EndLabel, measurer);
        }
    }

    private static Rect2D LabelBox(string text, Point2D centre, TextStyle style, ITextMeasurer measurer)
    {
        TextMetrics[] metrics = [.. text.Split('\n').Select(line => measurer.Measure(line, style))];
        double width = metrics.Max(metric => metric.Width);
        double height = metrics.Sum(metric => metric.Height);

        return new Rect2D(centre.X - (width / 2), centre.Y - (height / 2), width, height);
    }

    private static Point2D EndLabelPoint(ConnectorRoute route, double t)
    {
        Point2D tangent = route.TangentAt(t);

        // To the left of the direction of travel, in a y-down world.
        return route.PointAt(t) + (new Point2D(tangent.Y, -tangent.X) * EndLabelOffset);
    }

    // A label centred on a point, line by line, over an optional rounded background.
    private void DrawLabel(IDrawingSurface surface, string text, Point2D centre, TextStyle style, ColorValue color, ColorValue? background)
    {
        string[] lines = text.Split('\n');
        TextMetrics[] metrics = [.. lines.Select(line => _measurer.Measure(line, style))];
        double width = metrics.Max(metric => metric.Width);
        double height = metrics.Sum(metric => metric.Height);
        double top = centre.Y - (height / 2);

        if (background is { } fill)
        {
            surface.PushTransform(Matrix2D.CreateTranslation(centre.X - (width / 2) - LabelPadding, top - LabelPadding));
            surface.DrawPath(ShapeGeometry.RoundedRectangle(width + (2 * LabelPadding), height + (2 * LabelPadding), 3), fill, null);
            surface.PopTransform();
        }

        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length > 0)
            {
                surface.DrawText(new TextLine(lines[i], new Point2D(centre.X - (metrics[i].Width / 2), top), metrics[i].Baseline), style, color);
            }

            top += metrics[i].Height;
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

        if (shape is UmlClassifierShape classifier)
        {
            RenderClassifier(classifier, surface, theme);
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
                surface.DrawPath(ShapeGeometry.Outline(geometric), style.Fill, new Stroke(style.Stroke, StrokeThickness));

                if (ShapeGeometry.Details(geometric) is { } details)
                {
                    surface.DrawPath(details, null, new Stroke(style.Stroke, StrokeThickness));
                }
            }

            DrawCentredText(surface, geometric.Text, new Rect2D(0, 0, geometric.Width, geometric.Height), TextStyleOf(geometric), textColor);
        }
        finally
        {
            surface.PopTransform();
        }
    }

    /// <summary>
    /// How a geometric shape's text is set: its size and font family.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The style.</returns>
    public static TextStyle TextStyleOf(GeometricShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        return new TextStyle(shape.FontSize, FontFamily: shape.FontFamily);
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
