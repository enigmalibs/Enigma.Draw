using System.Collections.Immutable;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// How a line is broken up.
/// </summary>
public enum StrokeDash
{
    /// <summary>An unbroken line.</summary>
    Solid,

    /// <summary>Dashes of 8 with gaps of 5.</summary>
    Dashed,

    /// <summary>Dots of 2 with gaps of 4.</summary>
    Dotted,
}

/// <summary>
/// The dash patterns, in world units (multiples of the stroke's own length, not of its thickness).
/// </summary>
public static class StrokeDashes
{
    /// <summary>
    /// The on/off lengths of a dash style; empty for a solid line.
    /// </summary>
    /// <param name="dash">The dash style.</param>
    /// <returns>The pattern.</returns>
    public static ImmutableArray<double> Pattern(StrokeDash dash) => dash switch
    {
        StrokeDash.Dashed => [8, 5],
        StrokeDash.Dotted => [2, 4],
        _ => [],
    };
}
