using System;
using System.Globalization;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// A colour with an alpha channel, independent of any UI framework.
/// </summary>
/// <param name="A">The alpha channel; 255 is opaque.</param>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
public readonly record struct ColorValue(byte A, byte R, byte G, byte B)
{
    /// <summary>
    /// Gets a value indicating whether the colour is fully opaque.
    /// </summary>
    public bool IsOpaque => A == 255;

    /// <summary>
    /// Reads <c>#RRGGBB</c> or <c>#AARRGGBB</c>.
    /// </summary>
    /// <param name="text">The colour text.</param>
    /// <returns>The colour.</returns>
    /// <exception cref="FormatException">The text is neither form.</exception>
    public static ColorValue Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length is not (7 or 9) || text[0] != '#'
            || !uint.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value))
        {
            throw new FormatException($"'{text}' is not a #RRGGBB or #AARRGGBB colour.");
        }

        if (text.Length == 7)
        {
            value |= 0xFF000000;
        }

        return new ColorValue((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    /// <summary>
    /// The colour as <c>#RRGGBB</c> when opaque, else <c>#AARRGGBB</c>, in upper case.
    /// </summary>
    /// <returns>The text.</returns>
    public string ToHex()
        => IsOpaque
            ? string.Create(CultureInfo.InvariantCulture, $"#{R:X2}{G:X2}{B:X2}")
            : string.Create(CultureInfo.InvariantCulture, $"#{A:X2}{R:X2}{G:X2}{B:X2}");

    /// <summary>
    /// The colour as <c>#RRGGBB</c>, dropping the alpha channel.
    /// </summary>
    /// <returns>The text.</returns>
    public string ToRgbHex() => string.Create(CultureInfo.InvariantCulture, $"#{R:X2}{G:X2}{B:X2}");

    /// <summary>
    /// The same colour with another alpha.
    /// </summary>
    /// <param name="alpha">The alpha channel.</param>
    /// <returns>The colour.</returns>
    public ColorValue WithAlpha(byte alpha) => this with { A = alpha };
}
