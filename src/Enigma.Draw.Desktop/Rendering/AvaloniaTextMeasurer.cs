using System;
using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Enigma.Draw.Core.Rendering;
using TextMetrics = Enigma.Draw.Core.Rendering.TextMetrics;

namespace Enigma.Draw.Desktop.Rendering;

/// <summary>
/// Measures text with the fonts the screen draws it in.
/// </summary>
/// <remarks>Used on the UI thread only, like the rendering it serves.</remarks>
public sealed class AvaloniaTextMeasurer : ITextMeasurer
{
    private const int CacheLimit = 4096;

    private readonly Dictionary<(string Text, TextStyle Style), TextMetrics> _cache = [];

    /// <summary>
    /// The typeface of a style.
    /// </summary>
    /// <param name="style">The style.</param>
    /// <returns>The typeface.</returns>
    public static Typeface TypefaceOf(TextStyle style)
        => new(FontFamily.Default, style.Italic ? FontStyle.Italic : FontStyle.Normal, style.Bold ? FontWeight.Bold : FontWeight.Normal);

    /// <inheritdoc />
    public TextMetrics Measure(string text, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (_cache.TryGetValue((text, style), out TextMetrics cached))
        {
            return cached;
        }

        if (_cache.Count >= CacheLimit)
        {
            _cache.Clear();
        }

        using TextLayout layout = new(text, TypefaceOf(style), style.FontSize, foreground: null);
        TextMetrics metrics = new(layout.WidthIncludingTrailingWhitespace, layout.Height, layout.Baseline);
        _cache[(text, style)] = metrics;

        return metrics;
    }
}
