using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Export;

/// <summary>
/// Writes the drawing calls as SVG elements, one per line, indented by nesting. Numbers are written
/// in the invariant culture with at most two decimals.
/// </summary>
public sealed class SvgDrawingSurface : IDrawingSurface
{
    /// <summary>The font stack of every text element, Inter first, as the canvas draws it.</summary>
    public const string FontFamily = "Inter, 'Segoe UI', Helvetica, Arial, sans-serif";

    private readonly StringBuilder _output;
    private int _depth;

    /// <summary>
    /// Initializes a new instance of the <see cref="SvgDrawingSurface"/> class.
    /// </summary>
    /// <param name="output">Where the elements are appended.</param>
    /// <param name="depth">The nesting level of the first element, two spaces each.</param>
    public SvgDrawingSurface(StringBuilder output, int depth = 1)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _depth = depth;
    }

    /// <inheritdoc />
    public void PushTransform(Matrix2D transform)
    {
        Line(string.Create(
            CultureInfo.InvariantCulture,
            $"<g transform=\"matrix({N(transform.M11)} {N(transform.M12)} {N(transform.M21)} {N(transform.M22)} {N(transform.OffsetX)} {N(transform.OffsetY)})\">"));
        _depth++;
    }

    /// <inheritdoc />
    public void PopTransform()
    {
        _depth = Math.Max(0, _depth - 1);
        Line("</g>");
    }

    /// <inheritdoc />
    public void DrawPath(PathData path, ColorValue? fill, Stroke? stroke)
    {
        ArgumentNullException.ThrowIfNull(path);

        StringBuilder element = new($"<path d=\"{Escape(path.ToSvg())}\"");
        element.Append(Paint("fill", fill));

        if (stroke is { } outline)
        {
            element.Append(Paint("stroke", outline.Color))
                .Append(" stroke-width=\"").Append(N(outline.Thickness)).Append('"')
                .Append(" stroke-linejoin=\"round\"");

            // The canvas pen: round caps for dots, flat ends otherwise; dash lengths in world units.
            if (outline.Dash == StrokeDash.Dotted)
            {
                element.Append(" stroke-linecap=\"round\"");
            }

            IReadOnlyList<double> pattern = StrokeDashes.Pattern(outline.Dash);

            if (pattern.Count > 0)
            {
                element.Append(" stroke-dasharray=\"").Append(string.Join(' ', pattern.Select(N))).Append('"');
            }
        }

        Line(element.Append("/>").ToString());
    }

    /// <inheritdoc />
    public void DrawSvgPath(string svgPathData, ColorValue fill, double opacity)
    {
        ArgumentException.ThrowIfNullOrEmpty(svgPathData);

        double alpha = Math.Clamp(opacity, 0, 1) * fill.A / 255;
        string element = $"<path d=\"{Escape(svgPathData)}\" fill=\"{fill.ToRgbHex()}\"";

        Line(alpha < 1 ? $"{element} fill-opacity=\"{N(alpha)}\"/>" : $"{element}/>");
    }

    /// <inheritdoc />
    public void DrawText(TextLine line, TextStyle style, ColorValue color)
    {
        StringBuilder element = new($"<text x=\"{N(line.Origin.X)}\" y=\"{N(line.Origin.Y + line.Baseline)}\"");
        element.Append(" font-family=\"").Append(Escape(FamilyOf(style))).Append('"')
            .Append(" font-size=\"").Append(N(style.FontSize)).Append('"');

        if (style.Bold)
        {
            element.Append(" font-weight=\"700\"");
        }

        if (style.Italic)
        {
            element.Append(" font-style=\"italic\"");
        }

        if (style.Underline)
        {
            element.Append(" text-decoration=\"underline\"");
        }

        element.Append(Paint("fill", color))
            .Append(" xml:space=\"preserve\">")
            .Append(Escape(line.Text))
            .Append("</text>");

        Line(element.ToString());
    }

    /// <summary>
    /// Escapes a text for an element's content or a double-quoted attribute.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><c>&amp;</c>, <c>&lt;</c>, <c>&gt;</c> and <c>"</c> escaped.</returns>
    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return text.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal);
    }

    private static string N(double value) => PathData.FormatNumber(value);

    // The style's family, quoted for CSS, ahead of the default stack; the stack alone without one.
    private static string FamilyOf(TextStyle style)
        => string.IsNullOrWhiteSpace(style.FontFamily)
            ? FontFamily
            : $"'{style.FontFamily.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "\\'", StringComparison.Ordinal)}', {FontFamily}";

    // A colour as #RRGGBB, with its opacity apart when it is not opaque; none for no paint.
    private static string Paint(string attribute, ColorValue? color)
        => color switch
        {
            null => $" {attribute}=\"none\"",
            { IsOpaque: true } opaque => $" {attribute}=\"{opaque.ToRgbHex()}\"",
            { } translucent => $" {attribute}=\"{translucent.ToRgbHex()}\" {attribute}-opacity=\"{N(translucent.A / 255.0)}\"",
        };

    private void Line(string element) => _output.Append(' ', _depth * 2).Append(element).Append('\n');
}
