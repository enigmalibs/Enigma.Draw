using System;
using System.IO;
using Enigma.Configuration;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Rendering;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Draws the active diagram as SVG or PNG, in the theme, background and scale of the export settings.
/// </summary>
public sealed class ExportRenderer
{
    /// <summary>The status message when there is nothing to export.</summary>
    public const string NothingToExport = "Nothing to export";

    private readonly ActiveSession _active;
    private readonly IThemeService _theme;
    private readonly IConfig<AppSettings> _settings;
    private readonly PngRenderer _png;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportRenderer"/> class.
    /// </summary>
    /// <param name="active">The active document.</param>
    /// <param name="theme">Tells whether the application is shown dark.</param>
    /// <param name="settings">The export settings: scale, background and theme.</param>
    /// <param name="png">Draws the PNG images.</param>
    public ExportRenderer(ActiveSession active, IThemeService theme, IConfig<AppSettings> settings, PngRenderer png)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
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

    /// <summary>
    /// Takes what is to be exported from the active diagram.
    /// </summary>
    /// <param name="scope">The diagram, or the selection: the whole diagram when nothing is selected.</param>
    /// <returns>The drawing, or <see langword="null"/> when there is nothing to export.</returns>
    public ExportDrawing? Capture(ExportScope scope)
    {
        _active.CommitPendingInput();

        if (_active.Current is not { } session)
        {
            return null;
        }

        DiagramDocument document = DiagramExport.Scope(session.Editor.Document, scope == ExportScope.Selection ? session.Editor.Selection : null);

        return DiagramExport.ContentBounds(document, session.Measurer) is { } bounds
            ? new ExportDrawing(Path.GetFileNameWithoutExtension(_active.Title ?? "Untitled"), document, bounds.Size, session)
            : null;
    }

    /// <summary>
    /// Draws a drawing as SVG.
    /// </summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The SVG document.</returns>
    public string ToSvg(ExportDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);

        return SvgExporter.Export(drawing.Document, Theme, drawing.Session.Measurer, IncludeBackground) ?? throw Empty();
    }

    /// <summary>
    /// Draws a drawing as an image, at the scale of the settings or the largest one that fits the limits.
    /// Must run on the UI thread.
    /// </summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The image, for the caller to dispose of.</returns>
    public ExportImage ToImage(ExportDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);

        double requested = Settings.ExportScale;
        double scale = PngSizing.Fit(drawing.Size, requested);

        return _png.Render(drawing.Document, drawing.Session.Renderer, Theme, drawing.Session.Measurer, IncludeBackground, scale) is { } bitmap
            ? new ExportImage(bitmap, scale, requested)
            : throw Empty();
    }

    // Capture never gives an empty drawing.
    private static InvalidOperationException Empty() => new("The drawing is empty.");
}
