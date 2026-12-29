using System;

namespace Enigma.Draw.Core.Geometry;

/// <summary>
/// The rounding every geometry value written into a document goes through, so files stay clean.
/// </summary>
public static class GeometryRounding
{
    /// <summary>
    /// Rounds to two decimals, midpoints away from zero.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The rounded value.</returns>
    public static double Round(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Rounds both coordinates of a point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>The rounded point.</returns>
    public static Point2D Round(Point2D point) => new(Round(point.X), Round(point.Y));
}
