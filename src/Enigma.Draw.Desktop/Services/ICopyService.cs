using System.Threading.Tasks;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Puts the active diagram on the clipboard, for other applications.
/// </summary>
public interface ICopyService
{
    /// <summary>
    /// Puts the selection — the whole diagram when nothing is selected — on the clipboard as SVG text.
    /// </summary>
    /// <returns>A task that completes when the clipboard holds it, or the copy was given up.</returns>
    Task CopySvgAsync();

    /// <summary>
    /// Puts the selection — the whole diagram when nothing is selected — on the clipboard as an image.
    /// </summary>
    /// <returns>A task that completes when the clipboard holds it, or the copy was given up.</returns>
    Task CopyPngAsync();
}
