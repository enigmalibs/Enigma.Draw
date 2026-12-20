namespace Enigma.Draw.Core.Model;

/// <summary>
/// How a connector's line runs between its ends. Persisted by name.
/// </summary>
public enum ConnectorRouting
{
    /// <summary>A cubic curve leaving each attached end perpendicular to its side.</summary>
    Bezier,

    /// <summary>A straight segment.</summary>
    Straight,
}
