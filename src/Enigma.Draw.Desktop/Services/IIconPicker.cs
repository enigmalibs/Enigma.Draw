using System.Threading.Tasks;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// An icon and its weight, as picked.
/// </summary>
/// <param name="Name">The icon's kebab-case name.</param>
/// <param name="Weight">Its weight.</param>
public sealed record IconChoice(string Name, IconWeight Weight);

/// <summary>
/// Asks the user for an icon.
/// </summary>
public interface IIconPicker
{
    /// <summary>
    /// Shows the icon picker.
    /// </summary>
    /// <param name="current">The icon to start from, or <see langword="null"/>.</param>
    /// <returns>The icon chosen, or <see langword="null"/> when the user cancelled.</returns>
    Task<IconChoice?> PickAsync(IconChoice? current);
}
