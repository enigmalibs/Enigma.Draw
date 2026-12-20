using System;
using System.Collections.Generic;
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
}
