using System;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// The outlines of the geometric shapes, in the shape's local coordinates: its box is (0, 0)–(w, h).
/// </summary>
public static class ShapeGeometry
{
    /// <summary>
    /// The closed outline that is filled and stroked.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The outline.</returns>
    public static PathData Outline(GeometricShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        double w = shape.Width;
        double h = shape.Height;

        return shape.Kind switch
        {
            ShapeKind.Rectangle => RoundedRectangle(w, h, Math.Clamp(shape.CornerRadius, 0, Math.Min(w, h) / 2)),
            ShapeKind.Terminator => RoundedRectangle(w, h, Math.Min(w, h) / 2),
            ShapeKind.Ellipse => Ellipse(w, h),
            ShapeKind.Diamond => new PathBuilder().Polygon(new(w / 2, 0), new(w, h / 2), new(w / 2, h), new(0, h / 2)).Build(),
            ShapeKind.Triangle => new PathBuilder().Polygon(new(w / 2, 0), new(w, h), new(0, h)).Build(),
            ShapeKind.Parallelogram => Slanted(w, h, (s, w, h) => [new(s, 0), new(w, 0), new(w - s, h), new(0, h)]),
            ShapeKind.Trapezoid => Slanted(w, h, (s, w, h) => [new(s, 0), new(w - s, 0), new(w, h), new(0, h)]),
            ShapeKind.Hexagon => Hexagon(w, h),
            ShapeKind.Cylinder => Cylinder(w, h),
            ShapeKind.Document => Document(w, h),
            ShapeKind.Note => Note(w, h),
            _ => RoundedRectangle(w, h, 0), // PredefinedProcess, Text, and anything unknown.
        };
    }

    /// <summary>
    /// The lines drawn over the outline, stroked and never filled; <see langword="null"/> when the kind
    /// has none.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The details.</returns>
    public static PathData? Details(GeometricShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        double w = shape.Width;
        double h = shape.Height;

        switch (shape.Kind)
        {
            case ShapeKind.Cylinder:
            {
                double c = CylinderCap(w, h);

                // The lower half of the top ellipse, so the top reads as a lid.
                return new PathBuilder().MoveTo(0, c).ArcTo(w / 2, c, largeArc: false, clockwise: false, new(w, c)).Build();
            }

            case ShapeKind.PredefinedProcess:
            {
                double m = Math.Min(10, w / 4);

                return new PathBuilder().MoveTo(m, 0).LineTo(m, h).MoveTo(w - m, 0).LineTo(w - m, h).Build();
            }

            case ShapeKind.Note:
            {
                double f = NoteFold(w, h);

                return new PathBuilder().MoveTo(w - f, 0).LineTo(w - f, f).LineTo(w, f).Build();
            }

            default:
                return null;
        }
    }

    internal static PathData RoundedRectangle(double w, double h, double r)
    {
        if (r <= 0)
        {
            return new PathBuilder().Polygon(new(0, 0), new(w, 0), new(w, h), new(0, h)).Build();
        }

        return new PathBuilder()
            .MoveTo(r, 0)
            .LineTo(w - r, 0).ArcTo(r, r, false, true, new(w, r))
            .LineTo(w, h - r).ArcTo(r, r, false, true, new(w - r, h))
            .LineTo(r, h).ArcTo(r, r, false, true, new(0, h - r))
            .LineTo(0, r).ArcTo(r, r, false, true, new(r, 0))
            .Close()
            .Build();
    }

    private static PathData Ellipse(double w, double h)
        => new PathBuilder()
            .MoveTo(0, h / 2)
            .ArcTo(w / 2, h / 2, false, true, new(w, h / 2))
            .ArcTo(w / 2, h / 2, false, true, new(0, h / 2))
            .Close()
            .Build();

    private static PathData Slanted(double w, double h, Func<double, double, double, Point2D[]> corners)
        => new PathBuilder().Polygon(corners(Math.Min(0.2 * w, h), w, h)).Build();

    private static PathData Hexagon(double w, double h)
    {
        double s = Math.Min(0.25 * w, h / 2);

        return new PathBuilder().Polygon(new(s, 0), new(w - s, 0), new(w, h / 2), new(w - s, h), new(s, h), new(0, h / 2)).Build();
    }

    private static double CylinderCap(double w, double h) => Math.Min(0.15 * h, w / 2);

    private static PathData Cylinder(double w, double h)
    {
        double c = CylinderCap(w, h);

        return new PathBuilder()
            .MoveTo(0, c)
            .ArcTo(w / 2, c, false, true, new(w, c))
            .LineTo(w, h - c)
            .ArcTo(w / 2, c, false, true, new(0, h - c))
            .Close()
            .Build();
    }

    private static PathData Document(double w, double h)
    {
        double d = Math.Min(0.12 * h, 12);

        return new PathBuilder()
            .MoveTo(0, 0)
            .LineTo(w, 0)
            .LineTo(w, h - d)
            .CubicTo(new(0.75 * w, h - (3 * d)), new(0.25 * w, h + d), new(0, h - d))
            .Close()
            .Build();
    }

    private static double NoteFold(double w, double h) => Math.Min(14, Math.Min(w / 2, h / 2));

    private static PathData Note(double w, double h)
    {
        double f = NoteFold(w, h);

        return new PathBuilder().Polygon(new(0, 0), new(w - f, 0), new(w, f), new(w, h), new(0, h)).Build();
    }
}
