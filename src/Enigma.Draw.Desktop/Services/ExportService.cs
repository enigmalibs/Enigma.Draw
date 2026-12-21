using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Exports the active diagram, drawn in the application's current theme over its canvas background.
/// </summary>
public sealed class ExportService : IExportService
{
    /// <summary>The status message when there is nothing to export.</summary>
    public const string NothingToExport = "Nothing to export";

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly ActiveSession _active;
    private readonly IFilePrompts _prompts;
    private readonly IClipboardService _clipboard;
    private readonly IMessageService _messages;
    private readonly StatusMessages _status;
    private readonly IThemeService _theme;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportService"/> class.
    /// </summary>
    /// <param name="active">The active document.</param>
    /// <param name="prompts">Asks where to write a file.</param>
    /// <param name="clipboard">The clipboard.</param>
    /// <param name="messages">Reports a file that could not be written.</param>
    /// <param name="status">Tells what was done.</param>
    /// <param name="theme">Tells whether the application is shown dark.</param>
    public ExportService(ActiveSession active, IFilePrompts prompts, IClipboardService clipboard, IMessageService messages, StatusMessages status, IThemeService theme)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        _prompts = prompts ?? throw new ArgumentNullException(nameof(prompts));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
    }

    /// <inheritdoc />
    public async Task ExportSvgAsync(ExportScope scope)
    {
        if (_active.Current is not { } session)
        {
            return;
        }

        if (Svg(session, scope) is not { } svg)
        {
            _status.Show(NothingToExport);
            return;
        }

        string suggested = Path.GetFileNameWithoutExtension(_active.Title ?? "Untitled");

        if (await _prompts.AskWhereToExportAsync(suggested, ".svg", "SVG image") is not { } path)
        {
            return;
        }

        try
        {
            await File.WriteAllTextAsync(path, svg, Utf8WithoutBom);
            _status.Show($"Exported {path}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await _messages.ShowErrorAsync($"Could not export {Path.GetFileName(path)}", exception.Message);
        }
    }

    /// <inheritdoc />
    public async Task CopySvgAsync()
    {
        if (_active.Current is not { } session)
        {
            return;
        }

        ExportScope scope = session.Editor.Selection.Count > 0 ? ExportScope.Selection : ExportScope.Diagram;

        if (Svg(session, scope) is not { } svg)
        {
            _status.Show(NothingToExport);
            return;
        }

        try
        {
            await _clipboard.SetTextAsync(svg);
            _status.Show("Copied as SVG");
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            _status.Show("The clipboard is not available");
        }
    }

    // The theme the canvas is drawn in now.
    private DiagramTheme CurrentTheme => _theme.IsDark ? DiagramTheme.Dark : DiagramTheme.Light;

    private string? Svg(DiagramSession session, ExportScope scope)
        => SvgExporter.Export(
            DiagramExport.Scope(session.Editor.Document, scope == ExportScope.Selection ? session.Editor.Selection : null),
            CurrentTheme,
            session.Measurer,
            includeBackground: true);
}
