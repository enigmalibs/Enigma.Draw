using System;
using System.Collections.Generic;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Export;

/// <summary>
/// What an export covers.
/// </summary>
public static class DiagramExport
{
    /// <summary>The space left around the content, in world units.</summary>
    public const double Margin = 16;

    /// <summary>
    /// The area an export shows: every shape (rotated ones by their corners), every connector's route
    /// and labels, then a margin.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="measurer">Measures the labels.</param>
    /// <returns>The area, or <see langword="null"/> when the document is empty.</returns>
    public static Rect2D? ContentBounds(DiagramDocument document, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(measurer);

        if (DiagramBounds.Of(document) is not { } bounds)
        {
            return null;
        }

        foreach (Connector connector in document.Connectors)
        {
            if (ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route))
            {
                foreach (Rect2D label in DiagramRenderer.LabelBounds(connector, route, measurer))
                {
                    bounds = bounds.Union(label);
                }
            }
        }

        return bounds.Inflate(Margin);
    }

    /// <summary>
    /// The part of a document an export covers.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="selection">The selected ids; <see langword="null"/> or empty for the whole diagram.</param>
    /// <returns>The document itself, or the selection as <see cref="DiagramFragment.Extract"/> cuts it out.</returns>
    public static DiagramDocument Scope(DiagramDocument document, IReadOnlySet<string>? selection)
    {
        ArgumentNullException.ThrowIfNull(document);

        return selection is null || selection.Count == 0 ? document : DiagramFragment.Extract(document, selection);
    }
}
