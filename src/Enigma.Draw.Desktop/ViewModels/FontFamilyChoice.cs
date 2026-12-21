using Enigma.Draw.Desktop.Rendering;
using AvaloniaFontFamily = Avalonia.Media.FontFamily;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// A font family offered in the inspector.
/// </summary>
/// <param name="Name">The family's name; <see langword="null"/> for the default font.</param>
/// <param name="DisplayName">What the list shows.</param>
public sealed record FontFamilyChoice(string? Name, string DisplayName)
{
    /// <summary>
    /// The choice that sets a text back in the default font.
    /// </summary>
    public static readonly FontFamilyChoice Default = new(null, "Default (Inter)");

    /// <summary>
    /// Gets the family the choice is shown in.
    /// </summary>
    public AvaloniaFontFamily Preview => AvaloniaTextMeasurer.FamilyOf(Name);

    /// <summary>
    /// The choice for a family name.
    /// </summary>
    /// <param name="name">The name; <see langword="null"/> for the default font.</param>
    /// <returns>The choice.</returns>
    public static FontFamilyChoice Of(string? name) => name is null ? Default : new FontFamilyChoice(name, name);
}
