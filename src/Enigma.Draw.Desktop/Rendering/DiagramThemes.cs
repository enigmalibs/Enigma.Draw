using Avalonia.Styling;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Desktop.Rendering;

/// <summary>
/// Picks the diagram theme of a UI theme variant.
/// </summary>
public static class DiagramThemes
{
    /// <summary>
    /// <see cref="DiagramTheme.Dark"/> for a dark variant, <see cref="DiagramTheme.Light"/> for anything else.
    /// </summary>
    /// <param name="variant">The variant.</param>
    /// <returns>The theme.</returns>
    public static DiagramTheme From(ThemeVariant? variant)
        => variant == ThemeVariant.Dark || variant?.InheritVariant == ThemeVariant.Dark ? DiagramTheme.Dark : DiagramTheme.Light;
}
