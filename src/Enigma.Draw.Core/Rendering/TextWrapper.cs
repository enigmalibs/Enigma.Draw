using System;
using System.Collections.Generic;
using System.Text;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// One wrapped line and its measure.
/// </summary>
/// <param name="Text">The line.</param>
/// <param name="Metrics">Its size.</param>
public readonly record struct WrappedLine(string Text, TextMetrics Metrics);

/// <summary>
/// Breaks text into lines that fit a width.
/// </summary>
public static class TextWrapper
{
    /// <summary>
    /// Splits on line breaks, then wraps each paragraph greedily at spaces. A word wider than the width
    /// stays whole on its own line; an empty paragraph is an empty line.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="maxWidth">The width a line should fit.</param>
    /// <param name="style">How it is set.</param>
    /// <param name="measurer">Measures a line.</param>
    /// <returns>The lines, in order; none for empty text.</returns>
    public static IReadOnlyList<WrappedLine> Layout(string text, double maxWidth, TextStyle style, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measurer);

        List<WrappedLine> lines = [];

        if (text.Length == 0)
        {
            return lines;
        }

        foreach (string paragraph in text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            string[] words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (words.Length == 0)
            {
                lines.Add(new WrappedLine(string.Empty, measurer.Measure(string.Empty, style)));
                continue;
            }

            StringBuilder current = new(words[0]);

            for (int i = 1; i < words.Length; i++)
            {
                string candidate = current + " " + words[i];

                if (measurer.Measure(candidate, style).Width <= maxWidth)
                {
                    current.Append(' ').Append(words[i]);
                    continue;
                }

                string line = current.ToString();
                lines.Add(new WrappedLine(line, measurer.Measure(line, style)));
                current.Clear().Append(words[i]);
            }

            string last = current.ToString();
            lines.Add(new WrappedLine(last, measurer.Measure(last, style)));
        }

        return lines;
    }
}
