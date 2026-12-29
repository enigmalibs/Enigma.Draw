using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Connectors;

/// <summary>
/// Where connectors attach to shapes and the routes they take. Computed from the shapes every time:
/// moving a shape never rewrites its connectors.
/// </summary>
public static class ConnectorGeometry
{
    /// <summary>The shortest distance a control point keeps from its end.</summary>
    public const double MinControlDistance = 30;

    /// <summary>The longest distance a control point keeps from its end.</summary>
    public const double MaxControlDistance = 150;

    /// <summary>
    /// The anchor of one side of a shape, in world units: the middle of that side of its box, or of
    /// the slanted side of a triangle, parallelogram or trapezoid, so it lies on the outline.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="side">The side; not <see cref="AnchorSide.Auto"/>.</param>
    /// <returns>The point.</returns>
    public static Point2D AnchorPoint(Shape shape, AnchorSide side)
    {
        ArgumentNullException.ThrowIfNull(shape);

        double w = shape.Width;
        double h = shape.Height;
        double s = Math.Min(0.25 * w, h / 2);
        ShapeKind? kind = (shape as GeometricShape)?.Kind;

        Point2D local = (side, kind) switch
        {
            (AnchorSide.Top, _) => new(w / 2, 0),
            (AnchorSide.Bottom, _) => new(w / 2, h),
            (AnchorSide.Left, ShapeKind.Triangle) => new(w / 4, h / 2),
            (AnchorSide.Right, ShapeKind.Triangle) => new(3 * w / 4, h / 2),
            (AnchorSide.Left, ShapeKind.Parallelogram or ShapeKind.Trapezoid) => new(s / 2, h / 2),
            (AnchorSide.Right, ShapeKind.Parallelogram or ShapeKind.Trapezoid) => new(w - (s / 2), h / 2),
            (AnchorSide.Left, _) => new(0, h / 2),
            (AnchorSide.Right, _) => new(w, h / 2),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "A side must be resolved before its anchor is."),
        };

        return ShapeBounds.LocalToWorld(shape).Transform(local);
    }

    /// <summary>
    /// The anchor at a point along one side of a shape, in world units: where a line across the shape
    /// at that position — vertical for the top and bottom, horizontal for the left and right — first
    /// meets the outline coming in from that side. So an end on the top of an ellipse sits on the
    /// ellipse, and one on the left of a triangle on its slanted edge. A shape that is not a geometric
    /// shape is its box; where the line misses the outline, the end sits on the box's side.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="side">The side; not <see cref="AnchorSide.Auto"/>.</param>
    /// <param name="position">
    /// Where along the side, from 0 to 1 in the shape's own frame (clamped), or <see langword="null"/>
    /// for the side's usual anchor (<see cref="AnchorPoint(Shape, AnchorSide)"/>).
    /// </param>
    /// <returns>The point.</returns>
    public static Point2D AnchorPoint(Shape shape, AnchorSide side, double? position)
    {
        ArgumentNullException.ThrowIfNull(shape);

        if (position is not { } p || !double.IsFinite(p))
        {
            return AnchorPoint(shape, side);
        }

        p = Math.Clamp(p, 0, 1);
        double w = shape.Width;
        double h = shape.Height;
        bool across = side is AnchorSide.Top or AnchorSide.Bottom;
        bool fromStart = side is AnchorSide.Top or AnchorSide.Left;

        if (side is not (AnchorSide.Top or AnchorSide.Bottom or AnchorSide.Left or AnchorSide.Right))
        {
            throw new ArgumentOutOfRangeException(nameof(side), side, "A side must be resolved before its anchor is.");
        }

        // Along the top and bottom the line is x = p·w and the outline's y is wanted; along the left
        // and right, y = p·h and its x.
        double at = across ? p * w : p * h;
        double fallback = fromStart ? 0 : (across ? h : w);
        double? met = shape is GeometricShape geometric ? FirstCrossing(ShapeGeometry.Outline(geometric), across, at, fromStart) : null;
        double depth = met ?? fallback;
        Point2D local = across ? new(at, depth) : new(depth, at);

        return ShapeBounds.LocalToWorld(shape).Transform(local);
    }

    /// <summary>
    /// The direction a connector leaves a side in: its outward normal, turned with the shape.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="side">The side; not <see cref="AnchorSide.Auto"/>.</param>
    /// <returns>A unit vector.</returns>
    public static Point2D OutwardDirection(Shape shape, AnchorSide side)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Point2D local = side switch
        {
            AnchorSide.Top => new(0, -1),
            AnchorSide.Right => new(1, 0),
            AnchorSide.Bottom => new(0, 1),
            AnchorSide.Left => new(-1, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "A side must be resolved before its direction is."),
        };

        return ShapeBounds.LocalToWorld(shape).TransformVector(local).Normalized();
    }

    /// <summary>
    /// The side of a shape that faces a point, in the shape's own (unrotated) frame, relative to its
    /// proportions — so a wide, flat shape is left by its top or bottom unless the point is well to a side.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="toward">The point, in world units.</param>
    /// <returns>The side.</returns>
    public static AnchorSide ResolveSide(Shape shape, Point2D toward)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Point2D local = ShapeBounds.WorldToLocal(shape, toward);
        double dx = local.X - (shape.Width / 2);
        double dy = local.Y - (shape.Height / 2);

        return Math.Abs(dx) / shape.Width >= Math.Abs(dy) / shape.Height
            ? (dx >= 0 ? AnchorSide.Right : AnchorSide.Left)
            : (dy >= 0 ? AnchorSide.Bottom : AnchorSide.Top);
    }

    /// <summary>
    /// The route of a connector in a document.
    /// </summary>
    /// <param name="connector">The connector.</param>
    /// <param name="document">The document holding the shapes it is attached to.</param>
    /// <param name="route">The route, when there is one.</param>
    /// <returns>
    /// <see langword="false"/> when a shape it names is missing, a free end has no point, or its ends
    /// are less than one unit apart.
    /// </returns>
    public static bool TryRoute(Connector connector, DiagramDocument document, out ConnectorRoute route)
    {
        ArgumentNullException.ThrowIfNull(connector);
        ArgumentNullException.ThrowIfNull(document);

        route = null!;

        if (!TryFind(connector.Source, document, out Shape? sourceShape)
            || !TryFind(connector.Target, document, out Shape? targetShape)
            || Reference(connector.Source, sourceShape) is not { } sourceReference
            || Reference(connector.Target, targetShape) is not { } targetReference)
        {
            return false;
        }

        (Point2D start, Point2D? startDirection) = Locate(connector.Source, sourceShape, targetReference);
        (Point2D end, Point2D? endDirection) = Locate(connector.Target, targetShape, sourceReference);
        double length = (end - start).Length;

        if (length < 1)
        {
            return false;
        }

        if (connector.Routing == ConnectorRouting.Straight)
        {
            route = new ConnectorRoute(start, end, start + ((end - start) / 3), start + ((end - start) * (2.0 / 3)), IsBezier: false);
            return true;
        }

        double distance = Math.Clamp(length / 2, MinControlDistance, MaxControlDistance);
        Point2D control1 = startDirection is { } outOfStart ? start + (outOfStart * distance) : start + ((end - start) / 3);
        Point2D control2 = endDirection is { } outOfEnd ? end + (outOfEnd * distance) : end + ((start - end) / 3);
        route = new ConnectorRoute(start, end, control1, control2, IsBezier: true);

        return true;
    }

    private static bool TryFind(ConnectorEnd end, DiagramDocument document, out Shape? shape)
    {
        shape = end.ShapeId is { } id ? document.Shapes.FirstOrDefault(candidate => candidate.Id == id) : null;

        return end.ShapeId is null || shape is not null;
    }

    // What the other end aims at: an attached end's shape centre, or a free end's point.
    private static Point2D? Reference(ConnectorEnd end, Shape? shape) => shape?.Center ?? end.Point;

    private static (Point2D Point, Point2D? Direction) Locate(ConnectorEnd end, Shape? shape, Point2D otherReference)
    {
        if (shape is null)
        {
            return (end.Point!.Value, null);
        }

        // A position holds only on a side the end is fixed to.
        (AnchorSide side, double? position) = end.Side == AnchorSide.Auto
            ? (ResolveSide(shape, otherReference), null)
            : (end.Side, end.Position);

        return (AnchorPoint(shape, side, position), OutwardDirection(shape, side));
    }

    // Where the line (x = at when across, else y = at) crosses the outline: the smallest crossing when
    // coming from the start (top or left), else the largest; null when it never does.
    private static double? FirstCrossing(PathData outline, bool across, double at, bool fromStart)
    {
        double? best = null;

        void Consider(double value)
        {
            if (best is not { } current || (fromStart ? value < current : value > current))
            {
                best = value;
            }
        }

        foreach (IReadOnlyList<Point2D> figure in outline.Flatten())
        {
            for (int i = 1; i < figure.Count; i++)
            {
                (double a1, double b1) = across ? (figure[i - 1].X, figure[i - 1].Y) : (figure[i - 1].Y, figure[i - 1].X);
                (double a2, double b2) = across ? (figure[i].X, figure[i].Y) : (figure[i].Y, figure[i].X);

                if (a1 == a2)
                {
                    // Along the line itself: both ends are on it.
                    if (Math.Abs(a1 - at) < 1e-9)
                    {
                        Consider(b1);
                        Consider(b2);
                    }
                }
                else if ((a1 - at) * (a2 - at) <= 0)
                {
                    Consider(b1 + ((b2 - b1) * (at - a1) / (a2 - a1)));
                }
            }
        }

        return best;
    }
}
