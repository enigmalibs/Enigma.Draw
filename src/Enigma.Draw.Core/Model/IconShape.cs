namespace Enigma.Draw.Core.Model;

/// <summary>
/// A glyph from the icon set, stretched over the shape's box. It keeps its proportions when resized.
/// </summary>
public sealed record IconShape : Shape
{
    /// <summary>The icon a shape is given when its file names none.</summary>
    public const string MissingIcon = "question";

    /// <summary>
    /// Gets the icon's kebab-case name, e.g. <c>arrow-right</c>. An unknown name draws a placeholder box.
    /// </summary>
    public string Icon { get; init; } = "star";

    /// <summary>
    /// Gets the glyph's line weight.
    /// </summary>
    public IconWeight Weight { get; init; } = IconWeight.Regular;
}
