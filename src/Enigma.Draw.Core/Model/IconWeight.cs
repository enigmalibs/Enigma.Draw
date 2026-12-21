namespace Enigma.Draw.Core.Model;

/// <summary>
/// The line weight of an <see cref="IconShape"/>'s glyph.
/// </summary>
public enum IconWeight
{
    /// <summary>Hairline strokes.</summary>
    Thin,

    /// <summary>Light strokes.</summary>
    Light,

    /// <summary>The standard weight.</summary>
    Regular,

    /// <summary>Heavy strokes.</summary>
    Bold,

    /// <summary>Solid shapes.</summary>
    Fill,

    /// <summary>Regular strokes over a translucent fill.</summary>
    Duotone,
}
