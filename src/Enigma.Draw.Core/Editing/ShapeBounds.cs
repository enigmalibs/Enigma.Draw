using System;
using System.Collections.Generic;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// Where a shape lies in the world once its rotation is applied.
/// </summary>
public static class ShapeBounds
{
    /// <summary>
    /// The transform from the shape's local box (0, 0)–(w, h) to the world.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The transform.</returns>
    public static Matrix2D LocalToWorld(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Matrix2D translation = Matrix2D.CreateTranslation(shape.X, shape.Y);

        return shape.Rotation == 0 ? translation : translation * Matrix2D.CreateRotation(shape.Rotation, shape.Center);
    }

    /// <summary>
    /// A world point in the shape's local coordinates.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="world">The world point.</param>
    /// <returns>The local point.</returns>
    public static Point2D WorldToLocal(Shape shape, Point2D world)
    {
        ArgumentNullException.ThrowIfNull(shape);

        // A rotation and a translation always invert.
        return LocalToWorld(shape).TryInvert(out Matrix2D inverse) ? inverse.Transform(world) : world - new Point2D(shape.X, shape.Y);
    }

    /// <summary>
    /// The four corners in the world: top-left, top-right, bottom-right, bottom-left of the local box.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The corners.</returns>
    public static IReadOnlyList<Point2D> WorldCorners(Shape shape)
    {
        Matrix2D toWorld = LocalToWorld(shape);

        return
        [
            toWorld.Transform(new Point2D(0, 0)),
            toWorld.Transform(new Point2D(shape.Width, 0)),
            toWorld.Transform(new Point2D(shape.Width, shape.Height)),
            toWorld.Transform(new Point2D(0, shape.Height)),
        ];
    }

    /// <summary>
    /// The axis-aligned box around the rotated shape.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>The box.</returns>
    public static Rect2D WorldAabb(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        return shape.Rotation == 0 ? shape.Bounds : Rect2D.Bounding(WorldCorners(shape));
    }
}
