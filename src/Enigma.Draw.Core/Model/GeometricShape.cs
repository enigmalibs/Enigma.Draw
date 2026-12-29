namespace Enigma.Draw.Core.Model;

/// <summary>
/// One of the standard outlines, with a centred, wrapped text.
/// </summary>
public sealed record GeometricShape : Shape
{
    /// <summary>The size of a shape's text unless it says otherwise, in world units.</summary>
    public const double DefaultFontSize = 13;

    /// <summary>The smallest font size a shape's text takes, in world units.</summary>
    public const double MinFontSize = 4;

    /// <summary>The largest font size a shape's text takes, in world units.</summary>
    public const double MaxFontSize = 400;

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

    /// <summary>
    /// Gets the size of the text, in world units, from <see cref="MinFontSize"/> to <see cref="MaxFontSize"/>.
    /// </summary>
    public double FontSize { get; init; } = DefaultFontSize;

    /// <summary>
    /// Gets the name of the font family the text is set in; <see langword="null"/> for the default font.
    /// A family missing on the machine falls back to the default font.
    /// </summary>
    public string? FontFamily { get; init; }
}
