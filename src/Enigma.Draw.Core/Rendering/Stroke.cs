namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// How a path's outline is drawn. Joins are round; a dotted line has round caps.
/// </summary>
/// <param name="Color">The colour.</param>
/// <param name="Thickness">The width, in world units.</param>
/// <param name="Dash">The dash style.</param>
public readonly record struct Stroke(ColorValue Color, double Thickness, StrokeDash Dash = StrokeDash.Solid);
