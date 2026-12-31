using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The edits of a document, as pure functions: each returns a new document, or the same instance when
/// nothing changes, so a no-op adds no undo step.
/// </summary>
public static class DocumentEdits
{
    /// <summary>
    /// Adds a shape on top of the others.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="shape">The shape.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument Add(DiagramDocument document, Shape shape)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(shape);

        return document with { Shapes = document.Shapes.Add(shape) };
    }

    /// <summary>
    /// Replaces the shape with the same id, in place.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="shape">The new version of the shape.</param>
    /// <returns>The edited document; the same one when the id is unknown or the shape is unchanged.</returns>
    public static DiagramDocument ReplaceShape(DiagramDocument document, Shape shape)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(shape);

        int index = document.Shapes.FindIndex(existing => existing.Id == shape.Id);

        return index < 0 || document.Shapes[index].Equals(shape)
            ? document
            : document with { Shapes = document.Shapes.SetItem(index, shape) };
    }

    /// <summary>
    /// Changes any number of shapes, each in its place, in one pass.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="change">
    /// Gives the new version of a shape, with the same id; <see langword="null"/> leaves the shape as it is.
    /// </param>
    /// <returns>The edited document; the same one when no shape changes.</returns>
    public static DiagramDocument ChangeShapes(DiagramDocument document, Func<Shape, Shape?> change)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(change);

        ImmutableList<Shape>.Builder? shapes = null;
        int index = 0;

        foreach (Shape shape in document.Shapes)
        {
            if (change(shape) is { } changed && !changed.Equals(shape))
            {
                shapes ??= document.Shapes.ToBuilder();
                shapes[index] = changed;
            }

            index++;
        }

        return shapes is null ? document : document with { Shapes = shapes.ToImmutable() };
    }

    /// <summary>
    /// Moves shapes by a distance; pinned shapes stay where they are. Positions are rounded to two decimals.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">
    /// The shapes to move, and connectors whose free ends move with them; an attached end follows its
    /// shape, never the connector. Other ids are ignored.
    /// </param>
    /// <param name="dx">The horizontal distance.</param>
    /// <param name="dy">The vertical distance.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument Move(DiagramDocument document, IReadOnlySet<string> ids, double dx, double dy)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        if ((dx == 0 && dy == 0) || ids.Count == 0)
        {
            return document;
        }

        ImmutableList<Shape>.Builder shapes = document.Shapes.ToBuilder();
        bool changed = false;

        for (int i = 0; i < shapes.Count; i++)
        {
            Shape shape = shapes[i];

            if (shape.Pinned || !ids.Contains(shape.Id))
            {
                continue;
            }

            Shape moved = shape with { X = GeometryRounding.Round(shape.X + dx), Y = GeometryRounding.Round(shape.Y + dy) };

            if (!moved.Equals(shape))
            {
                shapes[i] = moved;
                changed = true;
            }
        }

        ImmutableList<Connector>.Builder connectors = document.Connectors.ToBuilder();
        bool connectorsChanged = false;

        ConnectorEnd Shift(ConnectorEnd end) => end is { ShapeId: null, Point: { } point }
            ? end with { Point = new Point2D(GeometryRounding.Round(point.X + dx), GeometryRounding.Round(point.Y + dy)) }
            : end;

        for (int i = 0; i < connectors.Count; i++)
        {
            Connector connector = connectors[i];

            if (!ids.Contains(connector.Id))
            {
                continue;
            }

            Connector moved = connector with { Source = Shift(connector.Source), Target = Shift(connector.Target) };

            if (!moved.Equals(connector))
            {
                connectors[i] = moved;
                connectorsChanged = true;
            }
        }

        return !changed && !connectorsChanged
            ? document
            : document with
            {
                Shapes = changed ? shapes.ToImmutable() : document.Shapes,
                Connectors = connectorsChanged ? connectors.ToImmutable() : document.Connectors,
            };
    }

    /// <summary>
    /// Adds a connector above the others.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="connector">The connector.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument AddConnector(DiagramDocument document, Connector connector)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(connector);

        return document with { Connectors = document.Connectors.Add(connector) };
    }

    /// <summary>
    /// Replaces the connector with the same id.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="connector">The new version of the connector.</param>
    /// <returns>The edited document; the same one when there is no such connector or nothing changed.</returns>
    public static DiagramDocument ReplaceConnector(DiagramDocument document, Connector connector)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(connector);

        int index = document.Connectors.FindIndex(existing => existing.Id == connector.Id);

        return index < 0 || document.Connectors[index].Equals(connector)
            ? document
            : document with { Connectors = document.Connectors.SetItem(index, connector) };
    }

    /// <summary>
    /// Turns shapes about their own centres; pinned shapes stay as they are.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The shapes to turn.</param>
    /// <param name="rotation">The new rotation of a shape, from its current one.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument Rotate(DiagramDocument document, IReadOnlySet<string> ids, Func<double, double> rotation)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(rotation);

        ImmutableList<Shape>.Builder shapes = document.Shapes.ToBuilder();
        bool changed = false;

        for (int i = 0; i < shapes.Count; i++)
        {
            Shape shape = shapes[i];

            if (shape.Pinned || !ids.Contains(shape.Id))
            {
                continue;
            }

            double next = GeometryRounding.Round(Angles.Normalize(rotation(shape.Rotation)));

            // 359.999… rounds to 360.
            next = next >= 360 ? 0 : next;

            if (next != shape.Rotation)
            {
                shapes[i] = shape with { Rotation = next };
                changed = true;
            }
        }

        return changed ? document with { Shapes = shapes.ToImmutable() } : document;
    }

    /// <summary>
    /// Deletes shapes and connectors, and every connector attached to a deleted shape.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="ids">The ids of the shapes and connectors to delete.</param>
    /// <returns>The edited document.</returns>
    public static DiagramDocument Delete(DiagramDocument document, IReadOnlySet<string> ids)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Count == 0)
        {
            return document;
        }

        HashSet<string> deletedShapes = [.. document.Shapes.Where(shape => ids.Contains(shape.Id)).Select(shape => shape.Id)];

        ImmutableList<Shape> shapes = deletedShapes.Count == 0
            ? document.Shapes
            : document.Shapes.RemoveAll(shape => deletedShapes.Contains(shape.Id));

        ImmutableList<Connector> connectors = document.Connectors.RemoveAll(connector =>
            ids.Contains(connector.Id)
            || (connector.Source.ShapeId is { } source && deletedShapes.Contains(source))
            || (connector.Target.ShapeId is { } target && deletedShapes.Contains(target)));

        return shapes.Count == document.Shapes.Count && connectors.Count == document.Connectors.Count
            ? document
            : document with { Shapes = shapes, Connectors = connectors };
    }
}
