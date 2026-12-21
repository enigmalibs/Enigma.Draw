using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// What a path segment does.
/// </summary>
public enum PathVerb
{
    /// <summary>Starts a new figure at <see cref="PathSegment.Point"/>.</summary>
    MoveTo,

    /// <summary>A straight line to <see cref="PathSegment.Point"/>.</summary>
    LineTo,

    /// <summary>A cubic Bézier curve to <see cref="PathSegment.Point"/>.</summary>
    CubicTo,

    /// <summary>An elliptical arc to <see cref="PathSegment.Point"/>.</summary>
    ArcTo,

    /// <summary>Closes the current figure.</summary>
    Close,
}

/// <summary>
/// One segment of a path.
/// </summary>
/// <param name="Verb">What it does.</param>
/// <param name="Point">The end point (unused by <see cref="PathVerb.Close"/>).</param>
/// <param name="Control1">The first control point of a cubic.</param>
/// <param name="Control2">The second control point of a cubic.</param>
/// <param name="RadiusX">An arc's horizontal radius.</param>
/// <param name="RadiusY">An arc's vertical radius.</param>
/// <param name="LargeArc">Whether an arc takes the longer way.</param>
/// <param name="Clockwise">Whether an arc turns clockwise on screen.</param>
public readonly record struct PathSegment(
    PathVerb Verb,
    Point2D Point,
    Point2D Control1 = default,
    Point2D Control2 = default,
    double RadiusX = 0,
    double RadiusY = 0,
    bool LargeArc = false,
    bool Clockwise = false);

/// <summary>
/// An immutable path: figures of lines, cubics and arcs. Converts to an Avalonia geometry and to an SVG
/// <c>d</c> attribute alike.
/// </summary>
public sealed class PathData
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PathData"/> class.
    /// </summary>
    /// <param name="segments">The segments, starting with a move.</param>
    public PathData(ImmutableArray<PathSegment> segments) => Segments = segments;

    /// <summary>
    /// Gets the segments.
    /// </summary>
    public ImmutableArray<PathSegment> Segments { get; }

    /// <summary>
    /// Formats a number the way every SVG output of the application does: invariant, at most two decimals.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string FormatNumber(double value)
    {
        double rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);

        return (rounded == 0 ? 0 : rounded).ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The path as an SVG <c>d</c> attribute.
    /// </summary>
    /// <returns>The path text, e.g. <c>M 0 0 L 10 0 Z</c>.</returns>
    public string ToSvg()
    {
        StringBuilder text = new();

        foreach (PathSegment segment in Segments)
        {
            if (text.Length > 0)
            {
                text.Append(' ');
            }

            switch (segment.Verb)
            {
                case PathVerb.MoveTo:
                    text.Append("M ").Append(Pair(segment.Point));
                    break;
                case PathVerb.LineTo:
                    text.Append("L ").Append(Pair(segment.Point));
                    break;
                case PathVerb.CubicTo:
                    text.Append("C ").Append(Pair(segment.Control1)).Append(' ').Append(Pair(segment.Control2)).Append(' ').Append(Pair(segment.Point));
                    break;
                case PathVerb.ArcTo:
                    text.Append("A ").Append(FormatNumber(segment.RadiusX)).Append(' ').Append(FormatNumber(segment.RadiusY))
                        .Append(" 0 ").Append(segment.LargeArc ? '1' : '0').Append(' ').Append(segment.Clockwise ? '1' : '0')
                        .Append(' ').Append(Pair(segment.Point));
                    break;
                case PathVerb.Close:
                    text.Append('Z');
                    break;
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// The path as polylines, one per figure: lines as they are, curves and arcs sampled. A closed
    /// figure ends where it started.
    /// </summary>
    /// <param name="segmentsPerCurve">
    /// How many straight pieces stand for a cubic, or for a quarter turn of an arc.
    /// </param>
    /// <returns>The figures' points, in the path's own units.</returns>
    public IReadOnlyList<IReadOnlyList<Point2D>> Flatten(int segmentsPerCurve = 16)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(segmentsPerCurve, 1);

        List<IReadOnlyList<Point2D>> figures = [];
        List<Point2D>? figure = null;

        foreach (PathSegment segment in Segments)
        {
            if (segment.Verb == PathVerb.MoveTo)
            {
                if (figure is { Count: > 1 })
                {
                    figures.Add(figure);
                }

                figure = [segment.Point];
                continue;
            }

            // A figure that does not start with a move starts at the origin, as in SVG.
            figure ??= [default];
            Point2D from = figure[^1];

            switch (segment.Verb)
            {
                case PathVerb.LineTo:
                    figure.Add(segment.Point);
                    break;
                case PathVerb.CubicTo:
                    for (int i = 1; i <= segmentsPerCurve; i++)
                    {
                        figure.Add(Cubic(from, segment.Control1, segment.Control2, segment.Point, (double)i / segmentsPerCurve));
                    }

                    break;
                case PathVerb.ArcTo:
                    AddArc(figure, from, segment, segmentsPerCurve);
                    break;
                case PathVerb.Close:
                    if (figure[0] != from)
                    {
                        figure.Add(figure[0]);
                    }

                    figures.Add(figure);
                    figure = [figure[0]];
                    break;
            }
        }

        if (figure is { Count: > 1 })
        {
            figures.Add(figure);
        }

        return figures;
    }

    private static Point2D Cubic(Point2D p0, Point2D p1, Point2D p2, Point2D p3, double t)
    {
        double u = 1 - t;

        return (p0 * (u * u * u)) + (p1 * (3 * u * u * t)) + (p2 * (3 * u * t * t)) + (p3 * (t * t * t));
    }

    // An SVG endpoint arc (never rotated here), turned into its centre form and sampled
    // (SVG 1.1, appendix F.6.5–F.6.6).
    private static void AddArc(List<Point2D> figure, Point2D from, PathSegment arc, int segmentsPerQuarter)
    {
        Point2D to = arc.Point;
        double rx = Math.Abs(arc.RadiusX);
        double ry = Math.Abs(arc.RadiusY);

        if (rx < 1e-9 || ry < 1e-9 || from == to)
        {
            figure.Add(to);
            return;
        }

        double x1 = (from.X - to.X) / 2;
        double y1 = (from.Y - to.Y) / 2;
        double lambda = ((x1 * x1) / (rx * rx)) + ((y1 * y1) / (ry * ry));

        if (lambda > 1)
        {
            rx *= Math.Sqrt(lambda);
            ry *= Math.Sqrt(lambda);
        }

        double numerator = (rx * rx * ry * ry) - (rx * rx * y1 * y1) - (ry * ry * x1 * x1);
        double denominator = (rx * rx * y1 * y1) + (ry * ry * x1 * x1);
        double root = Math.Sqrt(Math.Max(0, numerator / denominator)) * (arc.LargeArc == arc.Clockwise ? -1 : 1);
        double cx1 = root * rx * y1 / ry;
        double cy1 = -root * ry * x1 / rx;
        Point2D centre = new(cx1 + ((from.X + to.X) / 2), cy1 + ((from.Y + to.Y) / 2));

        double start = Math.Atan2((y1 - cy1) / ry, (x1 - cx1) / rx);
        double end = Math.Atan2((-y1 - cy1) / ry, (-x1 - cx1) / rx);
        double sweep = end - start;

        if (arc.Clockwise && sweep < 0)
        {
            sweep += 2 * Math.PI;
        }
        else if (!arc.Clockwise && sweep > 0)
        {
            sweep -= 2 * Math.PI;
        }

        int pieces = Math.Max(1, (int)Math.Ceiling(segmentsPerQuarter * Math.Abs(sweep) / (Math.PI / 2)));

        for (int i = 1; i < pieces; i++)
        {
            double angle = start + (sweep * i / pieces);
            figure.Add(new Point2D(centre.X + (rx * Math.Cos(angle)), centre.Y + (ry * Math.Sin(angle))));
        }

        figure.Add(to);
    }

    private static string Pair(Point2D point) => FormatNumber(point.X) + " " + FormatNumber(point.Y);
}
