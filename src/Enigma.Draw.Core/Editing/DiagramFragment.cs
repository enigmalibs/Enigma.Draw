using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// A part of a diagram cut out for the clipboard or a duplicate, and put back into a diagram.
/// </summary>
public static class DiagramFragment
{
    /// <summary>
    /// The selected shapes, in drawing order, and the connectors that go with them: every connector
    /// selected or joining two selected shapes. An end on a shape left out becomes a free point where
    /// the connector meets that shape in the full document; a connector with no route there is left out.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The selection.</param>
    /// <returns>The fragment, as a document; empty when nothing qualifies.</returns>
    public static DiagramDocument Extract(DiagramDocument document, IReadOnlySet<string> ids)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        ImmutableList<Shape> shapes = [.. document.Shapes.Where(shape => ids.Contains(shape.Id))];
        HashSet<string> shapeIds = [.. shapes.Select(shape => shape.Id)];

        bool Inside(ConnectorEnd end) => end.ShapeId is null || shapeIds.Contains(end.ShapeId);
        bool Joins(Connector connector) => connector.Source.ShapeId is { } source && shapeIds.Contains(source)
            && connector.Target.ShapeId is { } target && shapeIds.Contains(target);

        ImmutableList<Connector>.Builder connectors = ImmutableList.CreateBuilder<Connector>();

        foreach (Connector connector in document.Connectors.Where(connector => ids.Contains(connector.Id) || Joins(connector)))
        {
            if (Inside(connector.Source) && Inside(connector.Target))
            {
                connectors.Add(connector);
            }
            else if (ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route))
            {
                connectors.Add(connector with
                {
                    Source = Inside(connector.Source) ? connector.Source : ConnectorEnd.Free(GeometryRounding.Round(route.Start)),
                    Target = Inside(connector.Target) ? connector.Target : ConnectorEnd.Free(GeometryRounding.Round(route.End)),
                });
            }
        }

        return DiagramDocument.Empty with { Shapes = shapes, Connectors = connectors.ToImmutable() };
    }

    /// <summary>
    /// Adds a fragment to a document: every element gets a new id, shapes go on top, moved by an
    /// offset, and connectors follow them (free ends moved by the same offset).
    /// </summary>
    /// <param name="target">The document pasted into.</param>
    /// <param name="fragment">What is pasted.</param>
    /// <param name="offset">How far it moves.</param>
    /// <param name="newId">Makes a new element id.</param>
    /// <returns>The document, and the ids of the elements added.</returns>
    public static (DiagramDocument Document, ImmutableHashSet<string> NewIds) Paste(
        DiagramDocument target,
        DiagramDocument fragment,
        Point2D offset,
        Func<string> newId)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(fragment);
        ArgumentNullException.ThrowIfNull(newId);

        Dictionary<string, string> renamed = [];
        ImmutableHashSet<string>.Builder added = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);
        ImmutableList<Shape>.Builder shapes = target.Shapes.ToBuilder();
        ImmutableList<Connector>.Builder connectors = target.Connectors.ToBuilder();

        foreach (Shape shape in fragment.Shapes)
        {
            string id = newId();
            renamed[shape.Id] = id;
            added.Add(id);
            shapes.Add(shape with
            {
                Id = id,
                X = GeometryRounding.Round(shape.X + offset.X),
                Y = GeometryRounding.Round(shape.Y + offset.Y),
            });
        }

        ConnectorEnd Remap(ConnectorEnd end) => end with
        {
            ShapeId = end.ShapeId is { } shapeId && renamed.TryGetValue(shapeId, out string? mapped) ? mapped : end.ShapeId,
            Point = end.Point is { } point
                ? new Point2D(GeometryRounding.Round(point.X + offset.X), GeometryRounding.Round(point.Y + offset.Y))
                : null,
        };

        foreach (Connector connector in fragment.Connectors)
        {
            string id = newId();
            added.Add(id);
            connectors.Add(connector with { Id = id, Source = Remap(connector.Source), Target = Remap(connector.Target) });
        }

        return (target with { Shapes = shapes.ToImmutable(), Connectors = connectors.ToImmutable() }, added.ToImmutable());
    }
}
