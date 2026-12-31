using System.Threading.Tasks;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Reads and writes diagram files for the workspace, telling the user when that fails.
/// </summary>
public interface IDocumentFiles
{
    /// <summary>
    /// Reads a diagram; a failure is logged and shown, never thrown.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>The document, or <see langword="null"/> when it could not be read.</returns>
    Task<DiagramDocument?> TryLoadAsync(string path);

    /// <summary>
    /// Writes a diagram; a failure is logged and shown, never thrown.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="document">The document.</param>
    /// <returns>Whether the file was written.</returns>
    Task<bool> TrySaveAsync(string path, DiagramDocument document);

    /// <summary>
    /// Tells the user that a diagram cannot be saved as a file another tab has open.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>A task that completes once the user has read it.</returns>
    Task ReportOpenElsewhereAsync(string path);
}
