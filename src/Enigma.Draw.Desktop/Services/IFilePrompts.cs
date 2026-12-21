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

    /// <summary>
    /// Asks where to write an exported file.
    /// </summary>
    /// <param name="suggestedName">The file name offered, without its extension.</param>
    /// <param name="extension">The extension, with its dot, e.g. <c>.svg</c>.</param>
    /// <param name="typeDisplayName">What the file type is called, e.g. <c>SVG image</c>.</param>
    /// <returns>The chosen path, or <see langword="null"/> when cancelled.</returns>
    Task<string?> AskWhereToExportAsync(string suggestedName, string extension, string typeDisplayName);
}
