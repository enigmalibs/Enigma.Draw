using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// Which edge or centre <see cref="ArrangeOperations.Align"/> lines up.
/// </summary>
public enum Alignment
{
    /// <summary>The left edges.</summary>
    Left,

    /// <summary>The horizontal centres.</summary>
    HorizontalCenter,

    /// <summary>The right edges.</summary>
    Right,

    /// <summary>The top edges.</summary>
    Top,

    /// <summary>The vertical centres.</summary>
    VerticalCenter,

    /// <summary>The bottom edges.</summary>
    Bottom,
}

/// <summary>
/// The direction along which <see cref="ArrangeOperations.Distribute"/> spaces shapes.
/// </summary>
public enum DistributeAxis
{
    /// <summary>Left to right.</summary>
    Horizontal,

    /// <summary>Top to bottom.</summary>
    Vertical,
}

/// <summary>
/// Aligning, spacing, stacking and pinning shapes. Each works on bounding boxes, so a rotated shape
/// is arranged by the box around it; each returns the same document when nothing changes. Pinned
/// shapes never move: they are the reference the others are arranged against.
/// </summary>
public static class ArrangeOperations
{
    /// <summary>
    /// Lines up the edge or centre of the selected shapes' boxes. The reference is the box around
    /// the pinned selected shapes when there is one, else around all of them.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The selection; ids other than shapes' are ignored.</param>
    /// <param name="alignment">What to line up.</param>
    /// <returns>The edited document; unchanged with fewer than two shapes or none unpinned.</returns>
    public static DiagramDocument Align(DiagramDocument document, IReadOnlySet<string> ids, Alignment alignment)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        List<Shape> selected = [.. document.Shapes.Where(shape => ids.Contains(shape.Id))];

        if (selected.Count < 2 || selected.All(shape => shape.Pinned))
        {
            return document;
        }

        List<Shape> pinned = [.. selected.Where(shape => shape.Pinned)];
        Rect2D reference = Union(pinned.Count > 0 ? pinned : selected);
        Dictionary<string, Point2D> offsets = [];

        foreach (Shape shape in selected.Where(shape => !shape.Pinned))
        {
            Rect2D box = ShapeBounds.WorldAabb(shape);

            offsets[shape.Id] = alignment switch
            {
                Alignment.Left => new Point2D(reference.Left - box.Left, 0),
                Alignment.HorizontalCenter => new Point2D(reference.Center.X - box.Center.X, 0),
                Alignment.Right => new Point2D(reference.Right - box.Right, 0),
                Alignment.Top => new Point2D(0, reference.Top - box.Top),
                Alignment.VerticalCenter => new Point2D(0, reference.Center.Y - box.Center.Y),
                Alignment.Bottom => new Point2D(0, reference.Bottom - box.Bottom),
                _ => throw new ArgumentOutOfRangeException(nameof(alignment), alignment, null),
            };
        }

        return Translate(document, offsets);
    }

    /// <summary>
    /// Spaces the selected shapes evenly along an axis. Ordered by the centres of their boxes, the
    /// first, the last and every pinned shape stay; each run of shapes between two of them is laid
    /// out with equal gaps (which overlap evenly when the run does not fit).
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The selection; ids other than shapes' are ignored.</param>
    /// <param name="axis">The direction.</param>
    /// <returns>The edited document; unchanged with fewer than three shapes.</returns>
    public static DiagramDocument Distribute(DiagramDocument document, IReadOnlySet<string> ids, DistributeAxis axis)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        bool horizontal = axis == DistributeAxis.Horizontal;
        List<(Shape Shape, Rect2D Box)> ordered = [.. document.Shapes
            .Select((shape, z) => (Shape: shape, Z: z))
            .Where(entry => ids.Contains(entry.Shape.Id))
            .Select(entry => (entry.Shape, entry.Z, Box: ShapeBounds.WorldAabb(entry.Shape)))
            .OrderBy(entry => horizontal ? entry.Box.Center.X : entry.Box.Center.Y)
            .ThenBy(entry => entry.Z)
            .Select(entry => (entry.Shape, entry.Box))];

        if (ordered.Count < 3)
        {
            return document;
        }

        double Min(Rect2D box) => horizontal ? box.Left : box.Top;
        double Max(Rect2D box) => horizontal ? box.Right : box.Bottom;
        double Size(Rect2D box) => horizontal ? box.Width : box.Height;

        List<int> fixedIndices = [.. Enumerable.Range(0, ordered.Count)
            .Where(i => i == 0 || i == ordered.Count - 1 || ordered[i].Shape.Pinned)];
        Dictionary<string, Point2D> offsets = [];

        for (int f = 0; f + 1 < fixedIndices.Count; f++)
        {
            int a = fixedIndices[f];
            int b = fixedIndices[f + 1];

            if (b - a < 2)
            {
                continue;
            }

            double start = Max(ordered[a].Box);
            double runSize = 0;

            for (int i = a + 1; i < b; i++)
            {
                runSize += Size(ordered[i].Box);
            }

            double gap = (Min(ordered[b].Box) - start - runSize) / (b - a);
            double position = start + gap;

            for (int i = a + 1; i < b; i++)
            {
                double delta = position - Min(ordered[i].Box);
                offsets[ordered[i].Shape.Id] = horizontal ? new Point2D(delta, 0) : new Point2D(0, delta);
                position += Size(ordered[i].Box) + gap;
            }
        }

        return Translate(document, offsets);
    }

    /// <summary>
    /// Moves the selected shapes to the top of the drawing order, keeping their order among themselves.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The selection.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument BringToFront(DiagramDocument document, IReadOnlySet<string> ids)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        return Reorder(document, [.. document.Shapes.Where(shape => !ids.Contains(shape.Id)), .. document.Shapes.Where(shape => ids.Contains(shape.Id))]);
    }

    /// <summary>
    /// Moves the selected shapes to the bottom of the drawing order, keeping their order among themselves.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The selection.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument SendToBack(DiagramDocument document, IReadOnlySet<string> ids)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        return Reorder(document, [.. document.Shapes.Where(shape => ids.Contains(shape.Id)), .. document.Shapes.Where(shape => !ids.Contains(shape.Id))]);
    }

    /// <summary>
    /// Pins or unpins the selected shapes.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The selection.</param>
    /// <param name="pinned">Whether they are pinned.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument SetPinned(DiagramDocument document, IReadOnlySet<string> ids, bool pinned)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        bool changed = false;
        ImmutableList<Shape> shapes = document.Shapes.ConvertAll(shape =>
        {
            if (!ids.Contains(shape.Id) || shape.Pinned == pinned)
            {
                return shape;
            }

            changed = true;
            return shape with { Pinned = pinned };
        });

        return changed ? document with { Shapes = shapes } : document;
    }

    private static Rect2D Union(IEnumerable<Shape> shapes)
        => shapes.Select(ShapeBounds.WorldAabb).Aggregate((union, box) => union.Union(box));

    private static DiagramDocument Reorder(DiagramDocument document, ImmutableList<Shape> shapes)
        => shapes.SequenceEqual(document.Shapes, ReferenceEqualityComparer.Instance) ? document : document with { Shapes = shapes };

    private static DiagramDocument Translate(DiagramDocument document, Dictionary<string, Point2D> offsets)
    {
        bool changed = false;
        ImmutableList<Shape> shapes = document.Shapes.ConvertAll(shape =>
        {
            if (!offsets.TryGetValue(shape.Id, out Point2D offset))
            {
                return shape;
            }

            Shape moved = shape with { X = GeometryRounding.Round(shape.X + offset.X), Y = GeometryRounding.Round(shape.Y + offset.Y) };

            if (moved.Equals(shape))
            {
                return shape;
            }

            changed = true;
            return moved;
        });

        return changed ? document with { Shapes = shapes } : document;
    }
}
