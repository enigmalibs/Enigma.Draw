using System;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The geometry of dragging a resize handle.
/// </summary>
public static class ResizeMath
{
    /// <summary>
    /// The new unrotated bounds of a shape whose handle is dragged to a point. The edge or corner
    /// opposite the handle stays where it is in the world, also on a rotated shape; no side goes
    /// below <see cref="Shape.MinSize"/> and the box never flips.
    /// </summary>
    /// <param name="shape">The shape as it was when the drag began.</param>
    /// <param name="handle">The handle dragged; <see cref="HandleKind.Rotate"/> changes nothing.</param>
    /// <param name="worldPointer">Where the handle is now, in world units.</param>
    /// <param name="keepAspect">Whether a corner keeps the aspect ratio; ignored for an edge.</param>
    /// <param name="minimumSize">The smallest box the shape may take, beyond <see cref="Shape.MinSize"/>: a classifier's content.</param>
    /// <returns>The new bounds, rounded to two decimals.</returns>
    public static Rect2D Resize(Shape shape, HandleKind handle, Point2D worldPointer, bool keepAspect, Size2D? minimumSize = null)
    {
        ArgumentNullException.ThrowIfNull(shape);

        double minWidth = Math.Max(Shape.MinSize, minimumSize?.Width ?? 0);
        double minHeight = Math.Max(Shape.MinSize, minimumSize?.Height ?? 0);

        if (handle == HandleKind.Rotate)
        {
            return shape.Bounds;
        }

        double w = shape.Width;
        double h = shape.Height;
        Point2D local = ShapeBounds.WorldToLocal(shape, worldPointer);

        // Where the anchor sits within the box, as fractions: the opposite side of the handle.
        (double fx, double fy) = Anchor(handle);

        double newWidth = fx switch
        {
            1 => Math.Max(minWidth, w - local.X),  // A left handle; the right edge stays.
            0 => Math.Max(minWidth, local.X),      // A right handle; the left edge stays.
            _ => w,                                      // Top or bottom: the width is unchanged.
        };

        double newHeight = fy switch
        {
            1 => Math.Max(minHeight, h - local.Y),
            0 => Math.Max(minHeight, local.Y),
            _ => h,
        };

        if (keepAspect && SelectionHandles.IsCorner(handle) && w > 0 && h > 0)
        {
            double scale = Math.Max(Math.Max(newWidth / w, newHeight / h), Math.Max(minWidth / w, minHeight / h));
            newWidth = w * scale;
            newHeight = h * scale;
        }

        // The anchor's world position before, and its offset from the new box's centre after.
        Point2D anchorWorld = ShapeBounds.LocalToWorld(shape).Transform(new Point2D(fx * w, fy * h));
        Point2D fromCentre = new((fx - 0.5) * newWidth, (fy - 0.5) * newHeight);
        Point2D rotated = Matrix2D.CreateRotation(shape.Rotation, default).TransformVector(fromCentre);
        Point2D centre = anchorWorld - rotated;

        return new Rect2D(
            GeometryRounding.Round(centre.X - (newWidth / 2)),
            GeometryRounding.Round(centre.Y - (newHeight / 2)),
            GeometryRounding.Round(newWidth),
            GeometryRounding.Round(newHeight));
    }

    private static (double Fx, double Fy) Anchor(HandleKind handle) => handle switch
    {
        HandleKind.TopLeft => (1, 1),
        HandleKind.Top => (0.5, 1),
        HandleKind.TopRight => (0, 1),
        HandleKind.Right => (0, 0.5),
        HandleKind.BottomRight => (0, 0),
        HandleKind.Bottom => (0.5, 0),
        HandleKind.BottomLeft => (1, 0),
        _ => (1, 0.5), // Left.
    };
}
