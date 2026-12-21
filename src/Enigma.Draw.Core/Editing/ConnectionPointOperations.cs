using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// What <see cref="ConnectionPointOperations.Arrange"/> does with the connector ends on a shape.
/// </summary>
public enum ConnectionPointArrangement
{
    /// <summary>Spreads the ends on each side evenly along it, in the order their other ends lie, so no lines cross.</summary>
    Distribute,

    /// <summary>Gathers the ends on each side at its middle.</summary>
    Regroup,

    /// <summary>Gives every end back its automatic side, which faces the other end.</summary>
    Automatic,
}

/// <summary>
/// Pure edits of where connectors meet the selected shapes.
/// </summary>
public static class ConnectionPointOperations
{
    /// <summary>
    /// Whether any connector end is attached to one of the selected shapes.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="selection">The selected ids.</param>
    /// <returns><see langword="true"/> when there is something to arrange.</returns>
    public static bool HasConnectionPoints(DiagramDocument document, IReadOnlySet<string> selection)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selection);

        return selection.Count > 0 && document.Connectors.Any(connector =>
            (connector.Source.ShapeId is { } source && selection.Contains(source))
            || (connector.Target.ShapeId is { } target && selection.Contains(target)));
    }

    /// <summary>
    /// Arranges every connector end attached to a selected shape (pinned ones included). Each end
    /// counts on the side it meets now, an automatic end on the side it faces.
    /// <list type="bullet">
    /// <item><see cref="ConnectionPointArrangement.Distribute"/>: the <c>n</c> ends of a side, ordered by
    /// where their other end lies along it, go to <c>(i + 1) / (n + 1)</c>; the middle one, or a lone
    /// end, to the side's usual anchor.</item>
    /// <item><see cref="ConnectionPointArrangement.Regroup"/>: every end to the middle of its side.</item>
    /// <item><see cref="ConnectionPointArrangement.Automatic"/>: every end back to the automatic side.</item>
    /// </list>
    /// The first two fix each end on its side, so it no longer turns as shapes move.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <param name="selection">The selected ids.</param>
    /// <param name="mode">What to do.</param>
    /// <returns>The edited document, or the same instance when nothing changed.</returns>
    public static DiagramDocument Arrange(DiagramDocument document, IReadOnlySet<string> selection, ConnectionPointArrangement mode)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selection);

        Dictionary<string, Shape> shapes = [];

        foreach (Shape shape in document.Shapes)
        {
            shapes.TryAdd(shape.Id, shape);
        }

        List<Slot> slots = [];

        for (int i = 0; i < document.Connectors.Count; i++)
        {
            Connector connector = document.Connectors[i];
            AddSlot(slots, i, connector.Source, connector.Target, isSource: true, shapes, selection);
            AddSlot(slots, i, connector.Target, connector.Source, isSource: false, shapes, selection);
        }

        ImmutableList<Connector> connectors = document.Connectors;

        foreach (IGrouping<(string ShapeId, AnchorSide Side), Slot> side in slots.GroupBy(slot => (slot.ShapeId, slot.Side)))
        {
            // OrderBy is stable: ends level with each other keep the connectors' order.
            Slot[] ordered = [.. side.OrderBy(slot => slot.Along)];

            for (int k = 0; k < ordered.Length; k++)
            {
                Slot slot = ordered[k];
                Connector connector = connectors[slot.Connector];
                ConnectorEnd end = slot.IsSource ? connector.Source : connector.Target;
                ConnectorEnd next = mode switch
                {
                    ConnectionPointArrangement.Automatic => end with { Side = AnchorSide.Auto, Position = null },
                    ConnectionPointArrangement.Regroup => end with { Side = slot.Side, Position = null },
                    _ => end with { Side = slot.Side, Position = Evenly(k, ordered.Length) },
                };

                if (next != end)
                {
                    connectors = connectors.SetItem(slot.Connector, slot.IsSource ? connector with { Source = next } : connector with { Target = next });
                }
            }
        }

        return ReferenceEquals(connectors, document.Connectors) ? document : document with { Connectors = connectors };
    }

    private static void AddSlot(
        List<Slot> slots,
        int index,
        ConnectorEnd end,
        ConnectorEnd other,
        bool isSource,
        Dictionary<string, Shape> shapes,
        IReadOnlySet<string> selection)
    {
        if (end.ShapeId is not { } id || !selection.Contains(id) || !shapes.TryGetValue(id, out Shape? shape))
        {
            return;
        }

        // What the other end aims at, as routing has it: its shape's centre, or its free point.
        Point2D? toward = other.ShapeId is { } otherId ? (shapes.TryGetValue(otherId, out Shape? otherShape) ? otherShape.Center : null) : other.Point;

        if (toward is not { } reference)
        {
            return;
        }

        AnchorSide side = end.Side == AnchorSide.Auto ? ConnectorGeometry.ResolveSide(shape, reference) : end.Side;
        Point2D local = ShapeBounds.WorldToLocal(shape, reference);
        slots.Add(new Slot(index, isSource, id, side, side is AnchorSide.Top or AnchorSide.Bottom ? local.X : local.Y));
    }

    // The k-th of n even places along a side; the middle one is the side's usual anchor.
    private static double? Evenly(int k, int n)
    {
        double position = Math.Round((k + 1.0) / (n + 1), 4);

        return position == 0.5 ? null : position;
    }

    // One end on a selected shape: which connector and end, the side it meets, and where its other
    // end lies along that side, in the shape's frame.
    private readonly record struct Slot(int Connector, bool IsSource, string ShapeId, AnchorSide Side, double Along);
}
