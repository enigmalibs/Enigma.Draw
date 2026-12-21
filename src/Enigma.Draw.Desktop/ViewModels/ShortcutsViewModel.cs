using System.Collections.Generic;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The keyboard and mouse reference dialog.
/// </summary>
public sealed class ShortcutsViewModel
{
    /// <summary>
    /// Gets the groups to show.
    /// </summary>
    public IReadOnlyList<ShortcutGroup> Groups => ShortcutCatalog.Groups;
}
