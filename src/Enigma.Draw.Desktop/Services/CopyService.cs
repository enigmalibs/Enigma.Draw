using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Copies the active diagram as SVG or as an image.
/// </summary>
public sealed class CopyService : ICopyService
{
    private readonly ExportRenderer _renderer;
    private readonly IClipboardService _clipboard;
    private readonly StatusMessages _status;

    // The image last copied: the clipboard may read it until another copy replaces it.
    private ExportImage? _copied;

    /// <summary>
    /// Initializes a new instance of the <see cref="CopyService"/> class.
    /// </summary>
    /// <param name="renderer">Draws the diagram.</param>
    /// <param name="clipboard">The clipboard.</param>
    /// <param name="status">Tells what was done.</param>
    public CopyService(ExportRenderer renderer, IClipboardService clipboard, StatusMessages status)
    {
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        _status = status ?? throw new ArgumentNullException(nameof(status));
    }

    /// <inheritdoc />
    public async Task CopySvgAsync()
    {
        if (_renderer.Capture(ExportScope.Selection) is not { } drawing)
        {
            _status.Show(ExportRenderer.NothingToExport);
            return;
        }

        string svg = _renderer.ToSvg(drawing);

        if (await TryAsync(() => _clipboard.SetTextAsync(svg)))
        {
            _status.Show("Copied as SVG");
        }
    }

    /// <inheritdoc />
    public async Task CopyPngAsync()
    {
        if (_renderer.Capture(ExportScope.Selection) is not { } drawing)
        {
            _status.Show(ExportRenderer.NothingToExport);
            return;
        }

        ExportImage image = _renderer.ToImage(drawing);

        if (!await TryAsync(() => _clipboard.SetBitmapAsync(image.Bitmap)))
        {
            image.Dispose();
            return;
        }

        _copied?.Dispose();
        _copied = image;
        _status.Show(image.Describe("Copied", "Copied as PNG"));
    }

    private async Task<bool> TryAsync(Func<Task> copy)
    {
        try
        {
            await copy();

            return true;
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            _status.Show("The clipboard is not available");

            return false;
        }
    }
}
