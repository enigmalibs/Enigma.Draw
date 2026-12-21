using System.Collections.Generic;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The font families a text can be set in.
/// </summary>
public interface IFontCatalog
{
    /// <summary>
    /// Gets the names of the installed font families, each once, sorted.
    /// </summary>
    IReadOnlyList<string> Families { get; }
}
