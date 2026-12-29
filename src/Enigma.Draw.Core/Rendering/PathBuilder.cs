using System.Collections.Immutable;
using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// Builds a <see cref="PathData"/>.
/// </summary>
public sealed class PathBuilder
{
    private readonly ImmutableArray<PathSegment>.Builder _segments = ImmutableArray.CreateBuilder<PathSegment>();

    /// <summary>
    /// Starts a figure.
    /// </summary>
    /// <param name="point">Where.</param>
    /// <returns>This builder.</returns>
    public PathBuilder MoveTo(Point2D point)
    {
        _segments.Add(new PathSegment(PathVerb.MoveTo, point));
        return this;
    }

    /// <summary>
    /// Starts a figure.
    /// </summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <returns>This builder.</returns>
    public PathBuilder MoveTo(double x, double y) => MoveTo(new Point2D(x, y));

    /// <summary>
    /// Draws a straight line.
    /// </summary>
    /// <param name="point">To where.</param>
    /// <returns>This builder.</returns>
    public PathBuilder LineTo(Point2D point)
    {
        _segments.Add(new PathSegment(PathVerb.LineTo, point));
        return this;
    }

    /// <summary>
    /// Draws a straight line.
    /// </summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <returns>This builder.</returns>
    public PathBuilder LineTo(double x, double y) => LineTo(new Point2D(x, y));

    /// <summary>
    /// Draws a cubic Bézier curve.
    /// </summary>
    /// <param name="control1">The first control point.</param>
    /// <param name="control2">The second control point.</param>
    /// <param name="end">The end point.</param>
    /// <returns>This builder.</returns>
    public PathBuilder CubicTo(Point2D control1, Point2D control2, Point2D end)
    {
        _segments.Add(new PathSegment(PathVerb.CubicTo, end, control1, control2));
        return this;
    }

    /// <summary>
    /// Draws an elliptical arc (no axis rotation).
    /// </summary>
    /// <param name="radiusX">The horizontal radius.</param>
    /// <param name="radiusY">The vertical radius.</param>
    /// <param name="largeArc">Whether to take the longer way.</param>
    /// <param name="clockwise">Whether to turn clockwise on screen.</param>
    /// <param name="end">The end point.</param>
    /// <returns>This builder.</returns>
    public PathBuilder ArcTo(double radiusX, double radiusY, bool largeArc, bool clockwise, Point2D end)
    {
        _segments.Add(new PathSegment(PathVerb.ArcTo, end, RadiusX: radiusX, RadiusY: radiusY, LargeArc: largeArc, Clockwise: clockwise));
        return this;
    }

    /// <summary>
    /// Closes the current figure.
    /// </summary>
    /// <returns>This builder.</returns>
    public PathBuilder Close()
    {
        _segments.Add(new PathSegment(PathVerb.Close, default));
        return this;
    }

    /// <summary>
    /// Draws a closed polygon through the points.
    /// </summary>
    /// <param name="points">The corners, in order; at least one.</param>
    /// <returns>This builder.</returns>
    public PathBuilder Polygon(params Point2D[] points)
    {
        MoveTo(points[0]);

        for (int i = 1; i < points.Length; i++)
        {
            LineTo(points[i]);
        }

        return Close();
    }

    /// <summary>
    /// The path.
    /// </summary>
    /// <returns>The path built so far.</returns>
    public PathData Build() => new(_segments.ToImmutable());
}
