using System;
using System.Text.Json.Serialization;

namespace Enigma.Draw.Core.Geometry;

/// <summary>
/// A point, or a vector, in world units (device-independent pixels at 100 % zoom, Y down).
/// </summary>
/// <param name="X">The horizontal coordinate.</param>
/// <param name="Y">The vertical coordinate, growing downwards.</param>
public readonly record struct Point2D(double X, double Y)
{
    /// <summary>
    /// Gets the origin, (0, 0).
    /// </summary>
    public static Point2D Zero => default;

    /// <summary>
    /// Gets the length of this point read as a vector from the origin.
    /// </summary>
    [JsonIgnore]
    public double Length => Math.Sqrt((X * X) + (Y * Y));

    /// <summary>
    /// Adds two vectors.
    /// </summary>
    /// <param name="left">The first.</param>
    /// <param name="right">The second.</param>
    /// <returns>The sum.</returns>
    public static Point2D operator +(Point2D left, Point2D right) => new(left.X + right.X, left.Y + right.Y);

    /// <summary>
    /// Subtracts one vector from another.
    /// </summary>
    /// <param name="left">The minuend.</param>
    /// <param name="right">The subtrahend.</param>
    /// <returns>The difference.</returns>
    public static Point2D operator -(Point2D left, Point2D right) => new(left.X - right.X, left.Y - right.Y);

    /// <summary>
    /// Negates a vector.
    /// </summary>
    /// <param name="value">The vector.</param>
    /// <returns>The opposite vector.</returns>
    public static Point2D operator -(Point2D value) => new(-value.X, -value.Y);

    /// <summary>
    /// Scales a vector.
    /// </summary>
    /// <param name="value">The vector.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The scaled vector.</returns>
    public static Point2D operator *(Point2D value, double factor) => new(value.X * factor, value.Y * factor);

    /// <summary>
    /// Divides a vector by a scalar.
    /// </summary>
    /// <param name="value">The vector.</param>
    /// <param name="divisor">The divisor.</param>
    /// <returns>The divided vector.</returns>
    public static Point2D operator /(Point2D value, double divisor) => new(value.X / divisor, value.Y / divisor);

    /// <summary>
    /// The distance between this point and another.
    /// </summary>
    /// <param name="other">The other point.</param>
    /// <returns>The Euclidean distance.</returns>
    public double DistanceTo(Point2D other) => (other - this).Length;

    /// <summary>
    /// This vector scaled to a length of one, or <see cref="Zero"/> when it has no length.
    /// </summary>
    /// <returns>The unit vector.</returns>
    public Point2D Normalized()
    {
        double length = Length;

        return length > 0 ? this / length : Zero;
    }
}
