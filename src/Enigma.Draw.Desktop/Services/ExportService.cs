using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Enigma.Draw.Core.Files;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Writes the active diagram to an SVG or PNG file.
/// </summary>
public sealed class ExportService : IExportService
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly ExportRenderer _renderer;
    private readonly IFilePrompts _prompts;
    private readonly FileFailures _failures;
    private readonly StatusMessages _status;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportService"/> class.
    /// </summary>
    /// <param name="renderer">Draws the diagram.</param>
    /// <param name="prompts">Asks where to write a file.</param>
    /// <param name="failures">Reports a file that could not be written.</param>
    /// <param name="status">Tells what was done.</param>
    public ExportService(ExportRenderer renderer, IFilePrompts prompts, FileFailures failures, StatusMessages status)
    {
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        _prompts = prompts ?? throw new ArgumentNullException(nameof(prompts));
        _failures = failures ?? throw new ArgumentNullException(nameof(failures));
        _status = status ?? throw new ArgumentNullException(nameof(status));
    }

    /// <inheritdoc />
    public async Task ExportSvgAsync(ExportScope scope)
    {
        if (_renderer.Capture(scope) is not { } drawing)
        {
            _status.Show(ExportRenderer.NothingToExport);
            return;
        }

        if (await _prompts.AskWhereToExportAsync(drawing.Name, ".svg", "SVG image") is not { } path)
        {
            return;
        }

        byte[] svg = Utf8WithoutBom.GetBytes(_renderer.ToSvg(drawing));

        if (await TryWriteAsync(path, (stream, token) => stream.WriteAsync(svg, token).AsTask()))
        {
            _status.Show($"Exported {path}");
        }
    }

    /// <inheritdoc />
    public async Task ExportPngAsync(ExportScope scope)
    {
        if (_renderer.Capture(scope) is not { } drawing)
        {
            _status.Show(ExportRenderer.NothingToExport);
            return;
        }

        if (await _prompts.AskWhereToExportAsync(drawing.Name, ".png", "PNG image") is not { } path)
        {
            return;
        }

        using ExportImage image = _renderer.ToImage(drawing);

        if (await TryWriteAsync(
            path,
            (stream, _) =>
            {
                image.Bitmap.Save(stream, PngBitmapEncoderOptions.Default);

                return Task.CompletedTask;
            }))
        {
            _status.Show(image.Describe("Exported", $"Exported {path}"));
        }
    }

    private async Task<bool> TryWriteAsync(string path, Func<Stream, CancellationToken, Task> write)
    {
        try
        {
            await AtomicFile.WriteAsync(path, write);

            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _failures.ReportAsync("export", path, exception);

            return false;
        }
    }
}
