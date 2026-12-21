using System;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The geometry of dragging the rotate handle.
/// </summary>
public static class RotateMath
{
    /// <summary>
    /// The direction from a centre to a point, as a rotation: 0° straight up, clockwise positive.
    /// </summary>
    /// <param name="center">The centre of rotation.</param>
    /// <param name="worldPointer">The point.</param>
    /// <returns>The angle, in <c>[0, 360)</c>.</returns>
    public static double AngleTo(Point2D center, Point2D worldPointer)
    {
        Point2D delta = worldPointer - center;

        return Angles.Normalize(Math.Atan2(delta.X, -delta.Y) * 180 / Math.PI);
    }

    /// <summary>
    /// Rounds an angle to the step of the modifiers held: 15° with <c>Shift</c>, else 5° with
    /// <c>Control</c>, else 1°.
    /// </summary>
    /// <param name="degrees">The angle.</param>
    /// <param name="modifiers">The modifiers held.</param>
    /// <returns>The snapped angle, in <c>[0, 360)</c>.</returns>
    public static double Snap(double degrees, InputModifiers modifiers)
    {
        double step = modifiers.HasFlag(InputModifiers.Shift) ? 15
            : modifiers.HasFlag(InputModifiers.Control) ? 5
            : 1;

        return Angles.Normalize(Math.Round(degrees / step, MidpointRounding.AwayFromZero) * step);
    }
}
