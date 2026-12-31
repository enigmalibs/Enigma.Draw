using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// Finds the shapes of a document by id without going through all of them.
/// </summary>
/// <remarks>
/// A document never changes, and neither does its list of shapes: the index is made at the first question
/// about a list and lives as long as the list. It is not a member of the document, whose copies and
/// comparisons are about its content.
/// </remarks>
public static class ShapeIndex
{
    private static readonly ConditionalWeakTable<ImmutableList<Shape>, Dictionary<string, Shape>> Indexes = [];

    /// <summary>
    /// The shape with an id.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="id">The id.</param>
    /// <returns>The shape; the first one if several have the id; <see langword="null"/> when none has it.</returns>
    public static Shape? Find(DiagramDocument document, string id)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(id);

        return Indexes.GetValue(document.Shapes, Create).GetValueOrDefault(id);
    }

    private static Dictionary<string, Shape> Create(ImmutableList<Shape> shapes)
    {
        Dictionary<string, Shape> index = new(shapes.Count, StringComparer.Ordinal);

        foreach (Shape shape in shapes)
        {
            index.TryAdd(shape.Id, shape);
        }

        return index;
    }
}
