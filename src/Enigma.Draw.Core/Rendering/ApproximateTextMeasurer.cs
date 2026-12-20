using System;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// A font-free estimate: every character is 0.6 em wide, a line 1.4 em tall with its baseline at 1 em.
/// Deterministic, for tests and for thumbnails.
/// </summary>
public sealed class ApproximateTextMeasurer : ITextMeasurer
{
    /// <summary>
    /// Gets a shared instance.
    /// </summary>
    public static ApproximateTextMeasurer Instance { get; } = new();

    /// <inheritdoc />
    public TextMetrics Measure(string text, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(text);

        return new TextMetrics(0.6 * style.FontSize * text.Length, 1.4 * style.FontSize, style.FontSize);
    }
}
