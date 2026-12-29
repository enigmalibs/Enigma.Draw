namespace Enigma.Draw.Core.Settings;

/// <summary>
/// What an exported image shows behind the diagram.
/// </summary>
/// <remarks>
/// Persisted by name, so the numeric values may be reordered but the member names may not.
/// </remarks>
public enum ExportBackground
{
    /// <summary>The canvas colour of the export's theme.</summary>
    Solid = 0,

    /// <summary>Nothing: the image is transparent around and between the shapes.</summary>
    Transparent = 1,
}
