using System;
using System.Collections.Concurrent;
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

    private static readonly ConcurrentDictionary<string, FontFamily> Families = new(StringComparer.Ordinal);

    private readonly Dictionary<(string Text, TextStyle Style), TextMetrics> _cache = [];

    /// <summary>
    /// The typeface of a style: its family when it names one, else the default font. A family missing
    /// on the machine falls back to the default font when the text is laid out.
    /// </summary>
    /// <param name="style">The style.</param>
    /// <returns>The typeface.</returns>
    public static Typeface TypefaceOf(TextStyle style)
        => new(FamilyOf(style.FontFamily), style.Italic ? FontStyle.Italic : FontStyle.Normal, style.Bold ? FontWeight.Bold : FontWeight.Normal);

    /// <summary>
    /// The font family a name stands for.
    /// </summary>
    /// <param name="name">The family's name; <see langword="null"/> or blank for the default font.</param>
    /// <returns>The family.</returns>
    public static FontFamily FamilyOf(string? name)
        => string.IsNullOrWhiteSpace(name) ? FontFamily.Default : Families.GetOrAdd(name.Trim(), key => new FontFamily(key));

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
