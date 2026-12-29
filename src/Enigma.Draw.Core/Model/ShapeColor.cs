namespace Enigma.Draw.Core.Model;

/// <summary>
/// A named palette entry. Each is resolved per theme to a fill and a stroke, so a diagram stays
/// legible in both. Persisted by name.
/// </summary>
public enum ShapeColor
{
    /// <summary>The neutral entry.</summary>
    Default,

    /// <summary>Red.</summary>
    Red,

    /// <summary>Orange.</summary>
    Orange,

    /// <summary>Yellow.</summary>
    Yellow,

    /// <summary>Green.</summary>
    Green,

    /// <summary>Teal.</summary>
    Teal,

    /// <summary>Blue.</summary>
    Blue,

    /// <summary>Purple.</summary>
    Purple,

    /// <summary>Pink.</summary>
    Pink,

    /// <summary>Gray.</summary>
    Gray,
}
