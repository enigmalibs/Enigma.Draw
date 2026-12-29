using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Microsoft.Extensions.Logging;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The system clipboard, reached through the main window's: handed over once at start-up
/// (<see cref="SetClipboard"/>), as the dialog hosts are.
/// </summary>
/// <param name="logger">Where a clipboard that refused a text is noted.</param>
public sealed class ClipboardService(ILogger<ClipboardService> logger) : IClipboardService
{
    private readonly ILogger<ClipboardService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    private IClipboard? _clipboard;

    /// <summary>
    /// Hands the service the window's clipboard.
    /// </summary>
    /// <param name="clipboard">The clipboard, or <see langword="null"/> on a platform with none.</param>
    public void SetClipboard(IClipboard? clipboard) => _clipboard = clipboard;

    /// <inheritdoc />
    /// <remarks>
    /// A clipboard the system will not let go of — another program holding it open — fails here; the failure is logged
    /// and handed on, for the caller to tell the user in its own words.
    /// </remarks>
    public async Task SetTextAsync(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        IClipboard clipboard = Clipboard;

        try
        {
            await clipboard.SetTextAsync(text);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "The clipboard refused a text of {Length} characters.", text.Length);
            throw;
        }
    }

    /// <inheritdoc />
    /// <remarks>Fails, and is logged, the way <see cref="SetTextAsync"/> does.</remarks>
    public async Task<string?> TryGetTextAsync()
    {
        IClipboard clipboard = Clipboard;

        try
        {
            return await clipboard.TryGetTextAsync();
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "The clipboard could not be read.");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task SetBitmapAsync(Bitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        IClipboard clipboard = Clipboard;

        try
        {
            await clipboard.SetBitmapAsync(bitmap);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "The clipboard refused an image of {Width} × {Height} pixels.", bitmap.PixelSize.Width, bitmap.PixelSize.Height);
            throw;
        }
    }

    private IClipboard Clipboard => _clipboard ?? throw new InvalidOperationException("The window has not handed its clipboard over yet.");
}
