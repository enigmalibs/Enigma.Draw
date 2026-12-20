using System;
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

    private static string Pair(Point2D point) => FormatNumber(point.X) + " " + FormatNumber(point.Y);
}
