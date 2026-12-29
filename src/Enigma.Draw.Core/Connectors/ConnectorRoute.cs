using System;
using System.Collections.Generic;
using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Connectors;

/// <summary>
/// The path a connector takes: a cubic Bezier curve, or a straight line from start to end.
/// </summary>
/// <param name="Start">Where it leaves the source.</param>
/// <param name="End">Where it reaches the target.</param>
/// <param name="Control1">The first control point of a curve.</param>
/// <param name="Control2">The second control point of a curve.</param>
/// <param name="IsBezier">Whether it is a curve; else the control points are ignored.</param>
public sealed record ConnectorRoute(Point2D Start, Point2D End, Point2D Control1, Point2D Control2, bool IsBezier)
{
    /// <summary>
    /// A point along the route.
    /// </summary>
    /// <param name="t">From 0 (start) to 1 (end).</param>
    /// <returns>The point.</returns>
    public Point2D PointAt(double t)
    {
        if (!IsBezier)
        {
            return Start + ((End - Start) * t);
        }

        double u = 1 - t;

        return (Start * (u * u * u)) + (Control1 * (3 * u * u * t)) + (Control2 * (3 * u * t * t)) + (End * (t * t * t));
    }

    /// <summary>
    /// The direction of travel at a point of the route.
    /// </summary>
    /// <param name="t">From 0 (start) to 1 (end).</param>
    /// <returns>A unit vector; along the chord where the curve has no direction.</returns>
    public Point2D TangentAt(double t)
    {
        Point2D derivative = End - Start;

        if (IsBezier)
        {
            double u = 1 - t;
            Point2D curve = ((Control1 - Start) * (3 * u * u)) + ((Control2 - Control1) * (6 * u * t)) + ((End - Control2) * (3 * t * t));

            if (curve.Length > 1e-9)
            {
                derivative = curve;
            }
        }

        return derivative.Length > 1e-9 ? derivative / derivative.Length : new Point2D(1, 0);
    }

    /// <summary>
    /// The route as a polyline.
    /// </summary>
    /// <param name="segments">How many segments a curve is cut into.</param>
    /// <returns>Its points, start and end included; two for a straight route.</returns>
    public IReadOnlyList<Point2D> Flatten(int segments = 24)
    {
        if (!IsBezier)
        {
            return [Start, End];
        }

        segments = Math.Max(1, segments);
        List<Point2D> points = new(segments + 1);

        for (int i = 0; i <= segments; i++)
        {
            points.Add(PointAt((double)i / segments));
        }

        return points;
    }

    /// <summary>
    /// Gets the box around the route.
    /// </summary>
    public Rect2D Bounds => Rect2D.Bounding(Flatten());
}
