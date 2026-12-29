using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The system clipboard's text, for the ViewModels that cannot reach the window it belongs to.
/// </summary>
public interface IClipboardService
{
    /// <summary>
    /// Replaces what the clipboard holds with a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>A task that completes once the clipboard holds it.</returns>
    /// <exception cref="System.InvalidOperationException">The window has not handed its clipboard over yet.</exception>
    Task SetTextAsync(string text);

    /// <summary>
    /// Reads the clipboard's text.
    /// </summary>
    /// <returns>The text, or <see langword="null"/> when the clipboard holds none.</returns>
    /// <exception cref="System.InvalidOperationException">The window has not handed its clipboard over yet.</exception>
    Task<string?> TryGetTextAsync();

    /// <summary>
    /// Puts an image on the clipboard, replacing what it held.
    /// </summary>
    /// <param name="bitmap">The image; it must stay alive while the clipboard holds it.</param>
    /// <returns>A task that completes when the clipboard holds it.</returns>
    /// <exception cref="System.Runtime.InteropServices.ExternalException">The clipboard is busy or refused it.</exception>
    /// <exception cref="System.InvalidOperationException">No clipboard is available.</exception>
    Task SetBitmapAsync(Bitmap bitmap);
}
