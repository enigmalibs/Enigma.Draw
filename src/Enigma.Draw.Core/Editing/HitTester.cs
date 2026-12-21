using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// Finds the elements of a diagram at a point or in an area.
/// </summary>
public static class HitTester
{
    /// <summary>
    /// The topmost shape whose box, rotation included, contains a point.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="world">The point, in world units.</param>
    /// <returns>The shape, or <see langword="null"/> when there is none.</returns>
    public static Shape? ShapeAt(DiagramDocument document, Point2D world)
    {
        ArgumentNullException.ThrowIfNull(document);

        for (int i = document.Shapes.Count - 1; i >= 0; i--)
        {
            Shape shape = document.Shapes[i];
            Point2D local = ShapeBounds.WorldToLocal(shape, world);

            if (local.X >= 0 && local.Y >= 0 && local.X <= shape.Width && local.Y <= shape.Height)
            {
                return shape;
            }
        }

        return null;
    }

    /// <summary>
    /// The shapes whose box, rotation included, touches an area, in z-order.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="world">The area, in world units.</param>
    /// <returns>Their ids.</returns>
    public static IReadOnlyList<string> ShapesIn(DiagramDocument document, Rect2D world)
    {
        ArgumentNullException.ThrowIfNull(document);

        List<string> ids = [];

        foreach (Shape shape in document.Shapes)
        {
            if (ShapeBounds.WorldAabb(shape).Intersects(world))
            {
                ids.Add(shape.Id);
            }
        }

        return ids;
    }

    /// <summary>
    /// The topmost connector whose route passes within a distance of a point.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="world">The point, in world units.</param>
    /// <param name="tolerance">How far from the line still counts, in world units.</param>
    /// <returns>The connector, or <see langword="null"/>.</returns>
    public static Connector? ConnectorAt(DiagramDocument document, Point2D world, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(document);

        for (int i = document.Connectors.Count - 1; i >= 0; i--)
        {
            Connector connector = document.Connectors[i];

            if (ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route)
                && route.Bounds.Inflate(tolerance).Contains(world)
                && DistanceToPolyline(route.Flatten(), world) <= tolerance)
            {
                return connector;
            }
        }

        return null;
    }

    /// <summary>
    /// The element under a point: connectors first (they are drawn above shapes), then shapes.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="world">The point, in world units.</param>
    /// <param name="tolerance">How far from a connector still counts, in world units.</param>
    /// <returns>Its id, or <see langword="null"/>.</returns>
    public static string? ElementAt(DiagramDocument document, Point2D world, double tolerance)
        => ConnectorAt(document, world, tolerance)?.Id ?? ShapeAt(document, world)?.Id;

    /// <summary>
    /// The elements touching an area: the shapes of <see cref="ShapesIn"/>, then every connector whose
    /// route crosses it (a straight route flattens to its two ends, so its segments are tested, not
    /// only its points).
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="world">The area, in world units.</param>
    /// <returns>Their ids.</returns>
    public static IReadOnlyList<string> ElementsIn(DiagramDocument document, Rect2D world)
    {
        ArgumentNullException.ThrowIfNull(document);

        List<string> ids = [.. ShapesIn(document, world)];

        foreach (Connector connector in document.Connectors)
        {
            if (ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route)
                && Crosses(route.Flatten(), world))
            {
                ids.Add(connector.Id);
            }
        }

        return ids;
    }

    /// <summary>
    /// What a rubber band selects: the shapes it touches when there is at least one, else the
    /// connectors it touches.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="world">The band, in world units.</param>
    /// <returns>Their ids.</returns>
    public static IReadOnlyList<string> MarqueeSelection(DiagramDocument document, Rect2D world)
    {
        ArgumentNullException.ThrowIfNull(document);

        IReadOnlyList<string> shapes = ShapesIn(document, world);

        return shapes.Count > 0 ? shapes : ElementsIn(document, world);
    }

    private static bool Crosses(IReadOnlyList<Point2D> points, Rect2D area)
    {
        if (points.Any(area.Contains))
        {
            return true;
        }

        for (int i = 1; i < points.Count; i++)
        {
            if (SegmentCrosses(points[i - 1], points[i], area))
            {
                return true;
            }
        }

        return false;
    }

    // Liang–Barsky: clip the segment against the area; any part left means they meet.
    private static bool SegmentCrosses(Point2D a, Point2D b, Rect2D area)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double enter = 0;
        double leave = 1;

        foreach ((double p, double q) in new[]
        {
            (-dx, a.X - area.Left), (dx, area.Right - a.X), (-dy, a.Y - area.Top), (dy, area.Bottom - a.Y),
        })
        {
            if (p == 0)
            {
                if (q < 0)
                {
                    return false;
                }

                continue;
            }

            double t = q / p;

            if (p < 0)
            {
                enter = Math.Max(enter, t);
            }
            else
            {
                leave = Math.Min(leave, t);
            }

            if (enter > leave)
            {
                return false;
            }
        }

        return true;
    }

    private static double DistanceToPolyline(IReadOnlyList<Point2D> points, Point2D point)
    {
        double best = double.PositiveInfinity;

        for (int i = 1; i < points.Count; i++)
        {
            best = Math.Min(best, DistanceToSegment(points[i - 1], points[i], point));
        }

        return best;
    }

    private static double DistanceToSegment(Point2D a, Point2D b, Point2D point)
    {
        Point2D ab = b - a;
        double lengthSquared = (ab.X * ab.X) + (ab.Y * ab.Y);
        double t = lengthSquared == 0 ? 0 : Math.Clamp((((point.X - a.X) * ab.X) + ((point.Y - a.Y) * ab.Y)) / lengthSquared, 0, 1);

        return point.DistanceTo(a + (ab * t));
    }
}
