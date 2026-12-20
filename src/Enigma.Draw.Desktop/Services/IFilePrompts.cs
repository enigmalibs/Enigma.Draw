using System.Collections.Generic;
using System.Threading.Tasks;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The file pickers the File menu raises.
/// </summary>
public interface IFilePrompts
{
    /// <summary>
    /// Asks which diagrams to open.
    /// </summary>
    /// <returns>The chosen files; empty when the picker was cancelled.</returns>
    Task<IReadOnlyList<string>> AskDiagramsToOpenAsync();

    /// <summary>
    /// Asks where to save a diagram.
    /// </summary>
    /// <param name="suggestedName">The file name offered.</param>
    /// <returns>The chosen path, or <see langword="null"/> when the picker was cancelled.</returns>
    Task<string?> AskWhereToSaveAsync(string suggestedName);
}
