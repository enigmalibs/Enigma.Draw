using System;
using System.Globalization;
using System.Text;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Export;

/// <summary>
/// Writes a diagram as a standalone SVG document, drawn by the same renderer as the canvas.
/// </summary>
public static class SvgExporter
{
    /// <summary>
    /// Writes a document as SVG.
    /// </summary>
    /// <param name="document">What to export: a whole document, or a <see cref="DiagramExport.Scope"/>.</param>
    /// <param name="theme">The colours.</param>
    /// <param name="measurer">Measures the texts, as the renderer lays them out.</param>
    /// <param name="includeBackground">Whether the canvas background is painted under the diagram.</param>
    /// <returns>The SVG text, LF line ends and a final newline; <see langword="null"/> when there is nothing to export.</returns>
    public static string? Export(DiagramDocument document, DiagramTheme theme, ITextMeasurer measurer, bool includeBackground)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(measurer);

        if (DiagramExport.ContentBounds(document, measurer) is not { } bounds)
        {
            return null;
        }

        StringBuilder svg = new();
        string x = N(bounds.X);
        string y = N(bounds.Y);
        string width = N(bounds.Width);
        string height = N(bounds.Height);

        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"{x} {y} {width} {height}\">\n");

        if (includeBackground)
        {
            svg.Append(CultureInfo.InvariantCulture, $"  <rect x=\"{x}\" y=\"{y}\" width=\"{width}\" height=\"{height}\" fill=\"{theme.CanvasBackground.ToRgbHex()}\"/>\n");
        }

        new DiagramRenderer(measurer).Render(document, new SvgDrawingSurface(svg), theme);

        return svg.Append("</svg>\n").ToString();
    }

    private static string N(double value) => PathData.FormatNumber(value);
}
