using System;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The extent of a diagram.
/// </summary>
public static class DiagramBounds
{
    /// <summary>
    /// The box around every shape, rotation included.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <returns>The box, or <see langword="null"/> when there is no shape.</returns>
    public static Rect2D? Of(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return document.Shapes.Count == 0
            ? null
            : document.Shapes.Select(ShapeBounds.WorldAabb).Aggregate((all, next) => all.Union(next));
    }
}
