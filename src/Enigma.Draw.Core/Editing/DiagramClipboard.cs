using System;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The text a fragment of a diagram travels as on the system clipboard: the document format with its
/// own <c>format</c> name, so another program's text or a whole diagram file is never taken for it.
/// </summary>
public static class DiagramClipboard
{
    /// <summary>The <c>format</c> a clipboard fragment carries.</summary>
    public const string FormatName = "enigma-draw/clipboard";

    /// <summary>The longest text read, in characters.</summary>
    public const int MaxLength = 32 * 1024 * 1024;

    /// <summary>
    /// Writes a fragment.
    /// </summary>
    /// <param name="fragment">The fragment.</param>
    /// <returns>The clipboard text.</returns>
    public static string Serialize(DiagramDocument fragment)
    {
        ArgumentNullException.ThrowIfNull(fragment);

        return DiagramSerializer.Serialize(fragment with { Format = FormatName, Version = DiagramDocument.CurrentVersion });
    }

    /// <summary>
    /// Reads a fragment from clipboard text, never throwing.
    /// </summary>
    /// <param name="text">The clipboard text.</param>
    /// <param name="fragment">The fragment, normalized; empty when the text is not one.</param>
    /// <returns><see langword="true"/> when the text is a fragment with at least one element.</returns>
    public static bool TryParse(string? text, out DiagramDocument fragment)
    {
        fragment = DiagramDocument.Empty;

        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength)
        {
            return false;
        }

        try
        {
            DiagramDocument parsed = DiagramSerializer.Deserialize(text, FormatName);

            if (parsed.Shapes.Count == 0 && parsed.Connectors.Count == 0)
            {
                return false;
            }

            fragment = parsed;
            return true;
        }
        catch (DiagramFormatException)
        {
            return false;
        }
    }
}
