using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Enigma.Configuration;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Rendering;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Exports the active diagram in the theme, background and scale of the export settings.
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
    private readonly IConfig<AppSettings> _settings;
    private readonly PngRenderer _png;

    // The image last copied: the clipboard may read it until another copy replaces it.
    private Bitmap? _copied;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportService"/> class.
    /// </summary>
    /// <param name="active">The active document.</param>
    /// <param name="prompts">Asks where to write a file.</param>
    /// <param name="clipboard">The clipboard.</param>
    /// <param name="messages">Reports a file that could not be written.</param>
    /// <param name="status">Tells what was done.</param>
    /// <param name="theme">Tells whether the application is shown dark.</param>
    /// <param name="settings">The export settings: scale, background and theme.</param>
    /// <param name="png">Draws the PNG images.</param>
    public ExportService(
        ActiveSession active,
        IFilePrompts prompts,
        IClipboardService clipboard,
        IMessageService messages,
        StatusMessages status,
        IThemeService theme,
        IConfig<AppSettings> settings,
        PngRenderer png)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        _prompts = prompts ?? throw new ArgumentNullException(nameof(prompts));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _png = png ?? throw new ArgumentNullException(nameof(png));
    }

    private AppSettings Settings => _settings.Value;

    // The theme of the settings; "same as the application" is the one it is shown in now.
    private DiagramTheme Theme => Settings.ExportTheme switch
    {
        ExportTheme.Light => DiagramTheme.Light,
        ExportTheme.Dark => DiagramTheme.Dark,
        _ => _theme.IsDark ? DiagramTheme.Dark : DiagramTheme.Light,
    };

    private bool IncludeBackground => Settings.ExportBackground == ExportBackground.Solid;

    /// <inheritdoc />
    public async Task ExportSvgAsync(ExportScope scope)
    {
        _active.CommitPendingInput();

        if (_active.Current is not { } session)
        {
            return;
        }

        if (SvgExporter.Export(Scoped(session, scope), Theme, session.Measurer, IncludeBackground) is not { } svg)
        {
            _status.Show(NothingToExport);
            return;
        }

        if (await AskWhereAsync(".svg", "SVG image") is not { } path)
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
            await ReportAsync(path, exception);
        }
    }

    /// <inheritdoc />
    public async Task CopySvgAsync()
    {
        _active.CommitPendingInput();

        if (_active.Current is not { } session)
        {
            return;
        }

        if (SvgExporter.Export(Scoped(session, CopyScope(session)), Theme, session.Measurer, IncludeBackground) is not { } svg)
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

    /// <inheritdoc />
    public async Task ExportPngAsync(ExportScope scope)
    {
        _active.CommitPendingInput();

        if (_active.Current is not { } session)
        {
            return;
        }

        DiagramDocument document = Scoped(session, scope);

        if (DiagramExport.ContentBounds(document, session.Measurer) is not { } bounds)
        {
            _status.Show(NothingToExport);
            return;
        }

        if (await AskWhereAsync(".png", "PNG image") is not { } path)
        {
            return;
        }

        double requested = Settings.ExportScale;
        double scale = PngSizing.Fit(bounds.Size, requested);

        using RenderTargetBitmap? bitmap = _png.Render(document, session.Renderer, Theme, session.Measurer, IncludeBackground, scale);

        if (bitmap is null)
        {
            _status.Show(NothingToExport);
            return;
        }

        try
        {
            bitmap.Save(path, PngBitmapEncoderOptions.Default);
            _status.Show(scale < requested ? Lowered("Exported", scale, requested) : $"Exported {path}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await ReportAsync(path, exception);
        }
    }

    /// <inheritdoc />
    public async Task CopyPngAsync()
    {
        _active.CommitPendingInput();

        if (_active.Current is not { } session)
        {
            return;
        }

        DiagramDocument document = Scoped(session, CopyScope(session));

        if (DiagramExport.ContentBounds(document, session.Measurer) is not { } bounds)
        {
            _status.Show(NothingToExport);
            return;
        }

        double requested = Settings.ExportScale;
        double scale = PngSizing.Fit(bounds.Size, requested);

        if (_png.Render(document, session.Renderer, Theme, session.Measurer, IncludeBackground, scale) is not { } bitmap)
        {
            _status.Show(NothingToExport);
            return;
        }

        try
        {
            await _clipboard.SetBitmapAsync(bitmap);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            bitmap.Dispose();
            _status.Show("The clipboard is not available");
            return;
        }

        _copied?.Dispose();
        _copied = bitmap;
        _status.Show(scale < requested ? Lowered("Copied", scale, requested) : "Copied as PNG");
    }

    // A copy takes the selection, or the whole diagram when nothing is selected.
    private static ExportScope CopyScope(DiagramSession session)
        => session.Editor.Selection.Count > 0 ? ExportScope.Selection : ExportScope.Diagram;

    private static DiagramDocument Scoped(DiagramSession session, ExportScope scope)
        => DiagramExport.Scope(session.Editor.Document, scope == ExportScope.Selection ? session.Editor.Selection : null);

    private static string Lowered(string verb, double scale, double requested)
        => string.Create(CultureInfo.InvariantCulture, $"{verb} at {scale:0.##}× — the diagram is too large for {requested:0.##}×");

    private Task<string?> AskWhereAsync(string extension, string typeDisplayName)
        => _prompts.AskWhereToExportAsync(Path.GetFileNameWithoutExtension(_active.Title ?? "Untitled"), extension, typeDisplayName);

    private Task ReportAsync(string path, Exception exception)
        => _messages.ShowErrorAsync($"Could not export {Path.GetFileName(path)}", exception.Message);
}
