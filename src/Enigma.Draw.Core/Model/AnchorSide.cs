namespace Enigma.Draw.Core.Model;

/// <summary>
/// The side of a shape a connector end is attached to. Persisted by name.
/// </summary>
public enum AnchorSide
{
    /// <summary>The side facing the connector's other end, chosen as the shapes move.</summary>
    Auto,

    /// <summary>The middle of the top side.</summary>
    Top,

    /// <summary>The middle of the right side.</summary>
    Right,

    /// <summary>The middle of the bottom side.</summary>
    Bottom,

    /// <summary>The middle of the left side.</summary>
    Left,
}
