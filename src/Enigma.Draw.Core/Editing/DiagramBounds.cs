using System;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The extent of a diagram.
/// </summary>
public static class DiagramBounds
{
    /// <summary>
    /// The box around every shape, rotation included, and every connector's route.
    /// </summary>
    /// <param name="document">The diagram.</param>
    /// <returns>The box, or <see langword="null"/> when there is no shape.</returns>
    public static Rect2D? Of(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        Rect2D[] boxes =
        [
            .. document.Shapes.Select(ShapeBounds.WorldAabb),
            .. document.Connectors
                .Select(connector => ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route) ? route.Bounds : (Rect2D?)null)
                .OfType<Rect2D>(),
        ];

        return boxes.Length == 0 ? null : boxes.Aggregate((all, next) => all.Union(next));
    }
}
