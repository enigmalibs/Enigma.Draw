using System;

namespace Enigma.Draw.Core.Geometry;

/// <summary>
/// An affine transform in the row-vector convention of <c>Avalonia.Matrix</c>:
/// <c>x' = x·M11 + y·M21 + OffsetX</c>, <c>y' = x·M12 + y·M22 + OffsetY</c>.
/// </summary>
/// <param name="M11">Row 1, column 1.</param>
/// <param name="M12">Row 1, column 2.</param>
/// <param name="M21">Row 2, column 1.</param>
/// <param name="M22">Row 2, column 2.</param>
/// <param name="OffsetX">The horizontal translation.</param>
/// <param name="OffsetY">The vertical translation.</param>
public readonly record struct Matrix2D(double M11, double M12, double M21, double M22, double OffsetX, double OffsetY)
{
    /// <summary>
    /// Gets the identity transform.
    /// </summary>
    public static Matrix2D Identity { get; } = new(1, 0, 0, 1, 0, 0);

    /// <summary>
    /// Gets a value indicating whether this is the identity transform.
    /// </summary>
    public bool IsIdentity => this == Identity;

    /// <summary>
    /// A translation.
    /// </summary>
    /// <param name="dx">The horizontal offset.</param>
    /// <param name="dy">The vertical offset.</param>
    /// <returns>The transform.</returns>
    public static Matrix2D CreateTranslation(double dx, double dy) => new(1, 0, 0, 1, dx, dy);

    /// <summary>
    /// A translation.
    /// </summary>
    /// <param name="offset">The offset.</param>
    /// <returns>The transform.</returns>
    public static Matrix2D CreateTranslation(Point2D offset) => CreateTranslation(offset.X, offset.Y);

    /// <summary>
    /// A scale about the origin.
    /// </summary>
    /// <param name="sx">The horizontal factor.</param>
    /// <param name="sy">The vertical factor.</param>
    /// <returns>The transform.</returns>
    public static Matrix2D CreateScale(double sx, double sy) => new(sx, 0, 0, sy, 0, 0);

    /// <summary>
    /// A rotation about a centre; a positive angle turns clockwise on screen (Y down).
    /// </summary>
    /// <param name="degrees">The angle, in degrees.</param>
    /// <param name="center">The fixed point.</param>
    /// <returns>The transform.</returns>
    public static Matrix2D CreateRotation(double degrees, Point2D center)
    {
        double radians = Angles.ToRadians(degrees);
        double cos = Math.Cos(radians);
        double sin = Math.Sin(radians);

        // Exact quarter turns, so a shape rotated by 90° keeps whole-number corners.
        if (Math.Abs(cos) < 1e-12)
        {
            cos = 0;
        }

        if (Math.Abs(sin) < 1e-12)
        {
            sin = 0;
        }

        Matrix2D rotation = new(cos, sin, -sin, cos, 0, 0);

        return CreateTranslation(-center.X, -center.Y) * rotation * CreateTranslation(center.X, center.Y);
    }

    /// <summary>
    /// Composes two transforms: the left operand is applied first.
    /// </summary>
    /// <param name="first">The transform applied first.</param>
    /// <param name="second">The transform applied second.</param>
    /// <returns>The composition.</returns>
    public static Matrix2D operator *(Matrix2D first, Matrix2D second)
        => new(
            (first.M11 * second.M11) + (first.M12 * second.M21),
            (first.M11 * second.M12) + (first.M12 * second.M22),
            (first.M21 * second.M11) + (first.M22 * second.M21),
            (first.M21 * second.M12) + (first.M22 * second.M22),
            (first.OffsetX * second.M11) + (first.OffsetY * second.M21) + second.OffsetX,
            (first.OffsetX * second.M12) + (first.OffsetY * second.M22) + second.OffsetY);

    /// <summary>
    /// Applies the transform to a point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>The transformed point.</returns>
    public Point2D Transform(Point2D point)
        => new((point.X * M11) + (point.Y * M21) + OffsetX, (point.X * M12) + (point.Y * M22) + OffsetY);

    /// <summary>
    /// Applies the linear part of the transform — no translation — to a vector.
    /// </summary>
    /// <param name="vector">The vector.</param>
    /// <returns>The transformed vector.</returns>
    public Point2D TransformVector(Point2D vector)
        => new((vector.X * M11) + (vector.Y * M21), (vector.X * M12) + (vector.Y * M22));

    /// <summary>
    /// The inverse transform, when there is one.
    /// </summary>
    /// <param name="inverse">The inverse, or <see cref="Identity"/> when the transform is singular.</param>
    /// <returns><see langword="false"/> when the transform cannot be inverted.</returns>
    public bool TryInvert(out Matrix2D inverse)
    {
        double determinant = (M11 * M22) - (M12 * M21);

        if (Math.Abs(determinant) < 1e-12 || !double.IsFinite(determinant))
        {
            inverse = Identity;
            return false;
        }

        double m11 = M22 / determinant;
        double m12 = -M12 / determinant;
        double m21 = -M21 / determinant;
        double m22 = M11 / determinant;

        inverse = new Matrix2D(
            m11,
            m12,
            m21,
            m22,
            -((OffsetX * m11) + (OffsetY * m21)),
            -((OffsetX * m12) + (OffsetY * m22)));
        return true;
    }
}
