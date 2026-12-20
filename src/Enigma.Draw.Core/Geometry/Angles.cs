using System;

namespace Enigma.Draw.Core.Geometry;

/// <summary>
/// Angle helpers. Angles are degrees, clockwise on screen.
/// </summary>
public static class Angles
{
    /// <summary>
    /// Brings an angle into <c>[0, 360)</c>.
    /// </summary>
    /// <param name="degrees">Any finite angle.</param>
    /// <returns>The equivalent angle in range.</returns>
    public static double Normalize(double degrees)
    {
        double result = degrees % 360;

        if (result < 0)
        {
            result += 360;
        }

        // -0 and a remainder that rounds up to 360 both mean no rotation.
        return result >= 360 || result == 0 ? 0 : result;
    }

    /// <summary>
    /// Converts degrees to radians.
    /// </summary>
    /// <param name="degrees">The angle in degrees.</param>
    /// <returns>The angle in radians.</returns>
    public static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
