using System.Threading.Tasks;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Asks whether to save a document's changes before it is closed.
/// </summary>
public interface IUnsavedChangesPrompt
{
    /// <summary>
    /// Asks about one document.
    /// </summary>
    /// <param name="documentTitle">The document's name, as its tab shows it.</param>
    /// <returns>
    /// The answer. Dismissing the question — Escape, a click outside it — is
    /// <see cref="UnsavedChangesChoice.Cancel"/>: nothing is lost by not answering.
    /// </returns>
    Task<UnsavedChangesChoice> AskAsync(string documentTitle);
}
