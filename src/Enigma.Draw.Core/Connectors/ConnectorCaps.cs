using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Connectors;

/// <summary>
/// The outlines of connector ends, in world units.
/// </summary>
public static class ConnectorCaps
{
    /// <summary>
    /// The outline of a line end.
    /// </summary>
    /// <param name="cap">The end.</param>
    /// <param name="tip">Where the line ends.</param>
    /// <param name="direction">The unit vector pointing at <paramref name="tip"/>, along the line.</param>
    /// <returns>
    /// Its outline (<see langword="null"/> for none), whether it is filled with the line's colour, and
    /// how far the line is shortened so it stops at the cap's base.
    /// </returns>
    public static (PathData? Path, bool Filled, double Inset) Build(ConnectorCap cap, Point2D tip, Point2D direction)
    {
        // The normal, to the left of the direction of travel.
        Point2D normal = new(direction.Y, -direction.X);

        Point2D Back(double length) => tip - (direction * length);

        return cap switch
        {
            ConnectorCap.FilledArrow => (Triangle(tip, Back(10), normal, 4), true, 8),
            ConnectorCap.OpenArrow => (new PathBuilder().MoveTo(Back(10) + (normal * 5)).LineTo(tip).LineTo(Back(10) - (normal * 5)).Build(), false, 0),
            ConnectorCap.HollowTriangle => (Triangle(tip, Back(12), normal, 7), false, 12),
            ConnectorCap.HollowDiamond => (Diamond(tip, Back(8), Back(16), normal), false, 16),
            ConnectorCap.FilledDiamond => (Diamond(tip, Back(8), Back(16), normal), true, 16),
            _ => (null, false, 0),
        };
    }

    private static PathData Triangle(Point2D tip, Point2D back, Point2D normal, double halfWidth)
        => new PathBuilder().Polygon(tip, back + (normal * halfWidth), back - (normal * halfWidth)).Build();

    private static PathData Diamond(Point2D tip, Point2D middle, Point2D tail, Point2D normal)
        => new PathBuilder().Polygon(tip, middle + (normal * 5), tail, middle - (normal * 5)).Build();
}
