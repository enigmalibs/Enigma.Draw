using System;
using System.Collections.Generic;

namespace Enigma.Draw.Core.Geometry;

/// <summary>
/// An axis-aligned rectangle in world units.
/// </summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width, never negative for a rectangle built by this type.</param>
/// <param name="Height">The height, never negative for a rectangle built by this type.</param>
public readonly record struct Rect2D(double X, double Y, double Width, double Height)
{
    /// <summary>
    /// Gets the left edge.
    /// </summary>
    public double Left => X;

    /// <summary>
    /// Gets the top edge.
    /// </summary>
    public double Top => Y;

    /// <summary>
    /// Gets the right edge.
    /// </summary>
    public double Right => X + Width;

    /// <summary>
    /// Gets the bottom edge.
    /// </summary>
    public double Bottom => Y + Height;

    /// <summary>
    /// Gets the top-left corner.
    /// </summary>
    public Point2D TopLeft => new(X, Y);

    /// <summary>
    /// Gets the bottom-right corner.
    /// </summary>
    public Point2D BottomRight => new(Right, Bottom);

    /// <summary>
    /// Gets the centre.
    /// </summary>
    public Point2D Center => new(X + (Width / 2), Y + (Height / 2));

    /// <summary>
    /// Gets the size.
    /// </summary>
    public Size2D Size => new(Width, Height);

    /// <summary>
    /// The rectangle spanned by two opposite corners, in any order.
    /// </summary>
    /// <param name="a">One corner.</param>
    /// <param name="b">The opposite corner.</param>
    /// <returns>The rectangle.</returns>
    public static Rect2D FromPoints(Point2D a, Point2D b)
    {
        double left = Math.Min(a.X, b.X);
        double top = Math.Min(a.Y, b.Y);

        return new Rect2D(left, top, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }

    /// <summary>
    /// The smallest rectangle containing every point.
    /// </summary>
    /// <param name="points">The points; at least one.</param>
    /// <returns>The bounding rectangle.</returns>
    /// <exception cref="ArgumentException"><paramref name="points"/> is empty.</exception>
    public static Rect2D Bounding(IEnumerable<Point2D> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        double left = double.PositiveInfinity;
        double top = double.PositiveInfinity;
        double right = double.NegativeInfinity;
        double bottom = double.NegativeInfinity;
        bool any = false;

        foreach (Point2D point in points)
        {
            any = true;
            left = Math.Min(left, point.X);
            top = Math.Min(top, point.Y);
            right = Math.Max(right, point.X);
            bottom = Math.Max(bottom, point.Y);
        }

        if (!any)
        {
            throw new ArgumentException("At least one point is needed.", nameof(points));
        }

        return new Rect2D(left, top, right - left, bottom - top);
    }

    /// <summary>
    /// Whether a point lies inside the rectangle or on its edge.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public bool Contains(Point2D point)
        => point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;

    /// <summary>
    /// Whether two rectangles overlap or touch.
    /// </summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    public bool Intersects(Rect2D other)
        => Left <= other.Right && other.Left <= Right && Top <= other.Bottom && other.Top <= Bottom;

    /// <summary>
    /// The smallest rectangle containing both.
    /// </summary>
    /// <param name="other">The other rectangle.</param>
    /// <returns>The union.</returns>
    public Rect2D Union(Rect2D other)
    {
        double left = Math.Min(Left, other.Left);
        double top = Math.Min(Top, other.Top);

        return new Rect2D(left, top, Math.Max(Right, other.Right) - left, Math.Max(Bottom, other.Bottom) - top);
    }

    /// <summary>
    /// The rectangle grown by the same amount on every side (shrunk for a negative amount, never
    /// below an empty size).
    /// </summary>
    /// <param name="amount">How much to add on each side.</param>
    /// <returns>The inflated rectangle.</returns>
    public Rect2D Inflate(double amount)
    {
        double width = Math.Max(0, Width + (2 * amount));
        double height = Math.Max(0, Height + (2 * amount));

        return new Rect2D(Center.X - (width / 2), Center.Y - (height / 2), width, height);
    }

    /// <summary>
    /// The rectangle moved by a vector.
    /// </summary>
    /// <param name="offset">The vector.</param>
    /// <returns>The translated rectangle.</returns>
    public Rect2D Translate(Point2D offset) => this with { X = X + offset.X, Y = Y + offset.Y };
}
