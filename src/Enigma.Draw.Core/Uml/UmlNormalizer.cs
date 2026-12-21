using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Uml;

/// <summary>
/// Sizes every classifier of a document to its content.
/// </summary>
public static class UmlNormalizer
{
    // Classifiers are immutable: one found right for a measurer stays right, and is not measured again.
    private static readonly ConditionalWeakTable<UmlClassifierShape, ITextMeasurer> Normal = [];

    /// <summary>
    /// A document whose classifiers are sized to their content.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="measurer">Measures their texts.</param>
    /// <returns>The document; the same instance when every classifier was right.</returns>
    public static DiagramDocument Normalize(DiagramDocument document, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(measurer);

        ImmutableList<Shape>.Builder? shapes = null;

        for (int i = 0; i < document.Shapes.Count; i++)
        {
            if (document.Shapes[i] is not UmlClassifierShape classifier
                || (Normal.TryGetValue(classifier, out ITextMeasurer? known) && ReferenceEquals(known, measurer)))
            {
                continue;
            }

            UmlClassifierShape normalized = UmlClassifierLayout.Normalize(classifier, measurer);
            Normal.AddOrUpdate(normalized, measurer);

            if (!ReferenceEquals(normalized, classifier))
            {
                shapes ??= document.Shapes.ToBuilder();
                shapes[i] = normalized;
            }
        }

        return shapes is null ? document : document with { Shapes = shapes.ToImmutable() };
    }
}
