using System.Threading.Tasks;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// What an export covers.
/// </summary>
public enum ExportScope
{
    /// <summary>The whole diagram.</summary>
    Diagram,

    /// <summary>The selected elements, with the connectors between them.</summary>
    Selection,
}

/// <summary>
/// Gets the active diagram out of the application: as a file, or on the clipboard.
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Asks where to write an SVG file, then writes it. Problems are reported to the user, never thrown.
    /// </summary>
    /// <param name="scope">The diagram or the selection.</param>
    /// <returns>A task that completes when the file is written, or the export was given up.</returns>
    Task ExportSvgAsync(ExportScope scope);

    /// <summary>
    /// Puts the selection — the whole diagram when nothing is selected — on the clipboard as SVG text.
    /// </summary>
    /// <returns>A task that completes when the clipboard holds it, or the copy was given up.</returns>
    Task CopySvgAsync();

    /// <summary>
    /// Asks where to write a PNG file, then writes it at the scale of the settings — lower when the
    /// image would be too large, which the status bar then says. Problems are reported, never thrown.
    /// </summary>
    /// <param name="scope">The diagram or the selection.</param>
    /// <returns>A task that completes when the file is written, or the export was given up.</returns>
    Task ExportPngAsync(ExportScope scope);

    /// <summary>
    /// Puts the selection — the whole diagram when nothing is selected — on the clipboard as an image.
    /// </summary>
    /// <returns>A task that completes when the clipboard holds it, or the copy was given up.</returns>
    Task CopyPngAsync();
}
