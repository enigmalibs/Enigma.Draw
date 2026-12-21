namespace Enigma.Draw.Core.Model;

/// <summary>
/// One of the standard outlines, with a centred, wrapped text.
/// </summary>
public sealed record GeometricShape : Shape
{
    /// <summary>
    /// Gets the outline.
    /// </summary>
    public ShapeKind Kind { get; init; }

    /// <summary>
    /// Gets the corner radius of a <see cref="ShapeKind.Rectangle"/>, clamped to half the shorter side.
    /// </summary>
    public double CornerRadius { get; init; }

    /// <summary>
    /// Gets the text drawn in the shape; <c>\n</c> breaks a line.
    /// </summary>
    public string Text { get; init; } = string.Empty;
}
