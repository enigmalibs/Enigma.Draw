using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.TextFormatting;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;
using PathSegment = Enigma.Draw.Core.Rendering.PathSegment;
using TextLine = Enigma.Draw.Core.Rendering.TextLine;

namespace Enigma.Draw.Desktop.Rendering;

/// <summary>
/// Draws on an Avalonia <see cref="DrawingContext"/>: the screen, or a bitmap.
/// </summary>
/// <remarks>
/// Brushes, pens, parsed glyphs and text layouts are immutable and shared between frames, in caches
/// emptied once they pass a few thousand entries.
/// </remarks>
public sealed class AvaloniaDrawingSurface : IDrawingSurface
{
    private const int CacheLimit = 4096;

    private static readonly ConcurrentDictionary<(ColorValue Color, double Opacity), IImmutableBrush> Brushes = new();
    private static readonly ConcurrentDictionary<Stroke, ImmutablePen> Pens = new();
    private static readonly ConcurrentDictionary<string, Geometry> Glyphs = new();
    private static readonly ConcurrentDictionary<(string Text, TextStyle Style, ColorValue Color), TextLayout> Layouts = new();

    private readonly DrawingContext _context;
    private readonly Stack<DrawingContext.PushedState> _transforms = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="AvaloniaDrawingSurface"/> class.
    /// </summary>
    /// <param name="context">Where to draw.</param>
    public AvaloniaDrawingSurface(DrawingContext context)
        => _context = context ?? throw new ArgumentNullException(nameof(context));

    /// <summary>
    /// A Core colour as an Avalonia one.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <returns>The Avalonia colour.</returns>
    public static Color ToColor(ColorValue color) => Color.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>
    /// The shared brush of a colour.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <param name="opacity">The opacity, from 0 to 1.</param>
    /// <returns>The brush.</returns>
    public static IImmutableBrush BrushOf(ColorValue color, double opacity = 1)
        => Cached(Brushes, (color, opacity), key => new ImmutableSolidColorBrush(ToColor(key.Item1), key.Item2));

    /// <summary>
    /// A Core path as an Avalonia geometry.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>The geometry.</returns>
    public static Geometry ToGeometry(PathData path)
    {
        ArgumentNullException.ThrowIfNull(path);

        StreamGeometry geometry = new();

        using StreamGeometryContext figure = geometry.Open();
        bool open = false;

        foreach (PathSegment segment in path.Segments)
        {
            switch (segment.Verb)
            {
                case PathVerb.MoveTo:
                    if (open)
                    {
                        figure.EndFigure(false);
                    }

                    figure.BeginFigure(ToPoint(segment.Point), isFilled: true);
                    open = true;
                    break;
                case PathVerb.LineTo:
                    figure.LineTo(ToPoint(segment.Point));
                    break;
                case PathVerb.CubicTo:
                    figure.CubicBezierTo(ToPoint(segment.Control1), ToPoint(segment.Control2), ToPoint(segment.Point));
                    break;
                case PathVerb.ArcTo:
                    figure.ArcTo(
                        ToPoint(segment.Point),
                        new Size(segment.RadiusX, segment.RadiusY),
                        rotationAngle: 0,
                        segment.LargeArc,
                        segment.Clockwise ? SweepDirection.Clockwise : SweepDirection.CounterClockwise);
                    break;
                case PathVerb.Close:
                    if (open)
                    {
                        figure.EndFigure(true);
                        open = false;
                    }

                    break;
            }
        }

        if (open)
        {
            figure.EndFigure(false);
        }

        return geometry;
    }

    /// <inheritdoc />
    public void PushTransform(Matrix2D transform)
        => _transforms.Push(_context.PushTransform(new Matrix(transform.M11, transform.M12, transform.M21, transform.M22, transform.OffsetX, transform.OffsetY)));

    /// <inheritdoc />
    public void PopTransform() => _transforms.Pop().Dispose();

    /// <inheritdoc />
    public void DrawPath(PathData path, ColorValue? fill, Stroke? stroke)
        => _context.DrawGeometry(
            fill is { } color ? BrushOf(color) : null,
            stroke is { } outline ? PenOf(outline) : null,
            ToGeometry(path));

    /// <inheritdoc />
    public void DrawSvgPath(string svgPathData, ColorValue fill, double opacity)
    {
        ArgumentException.ThrowIfNullOrEmpty(svgPathData);

        Geometry glyph = Cached(Glyphs, svgPathData, Geometry.Parse);
        _context.DrawGeometry(BrushOf(fill, opacity), null, glyph);
    }

    /// <inheritdoc />
    public void DrawText(TextLine line, TextStyle style, ColorValue color)
    {
        TextLayout layout = Cached(
            Layouts,
            (line.Text, style, color),
            key => new TextLayout(
                key.Item1,
                AvaloniaTextMeasurer.TypefaceOf(key.Item2),
                key.Item2.FontSize,
                BrushOf(key.Item3),
                textDecorations: key.Item2.Underline ? TextDecorations.Underline : null));

        layout.Draw(_context, ToPoint(line.Origin));
    }

    private static Point ToPoint(Point2D point) => new(point.X, point.Y);

    private static ImmutablePen PenOf(Stroke stroke)
        => Cached(Pens, stroke, key =>
        {
            // Avalonia counts dashes in multiples of the pen's thickness; the patterns are in world units.
            IReadOnlyList<double> pattern = StrokeDashes.Pattern(key.Dash);
            ImmutableDashStyle? dashes = pattern.Count == 0 || key.Thickness <= 0
                ? null
                : new ImmutableDashStyle(pattern.Select(length => length / key.Thickness), 0);

            return new ImmutablePen(
                BrushOf(key.Color),
                key.Thickness,
                dashes,
                key.Dash == StrokeDash.Dotted ? PenLineCap.Round : PenLineCap.Flat,
                PenLineJoin.Round,
                miterLimit: 10);
        });

    // Entries are never disposed: a frame already recorded may still hold one.
    private static TValue Cached<TKey, TValue>(ConcurrentDictionary<TKey, TValue> cache, TKey key, Func<TKey, TValue> create)
        where TKey : notnull
    {
        if (cache.TryGetValue(key, out TValue? value))
        {
            return value;
        }

        if (cache.Count >= CacheLimit)
        {
            cache.Clear();
        }

        return cache.GetOrAdd(key, create);
    }
}
