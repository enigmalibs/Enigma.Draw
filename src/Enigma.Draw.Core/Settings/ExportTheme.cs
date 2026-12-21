namespace Enigma.Draw.Core.Settings;

/// <summary>
/// The colours an exported image is drawn in.
/// </summary>
/// <remarks>
/// Persisted by name, so the numeric values may be reordered but the member names may not.
/// </remarks>
public enum ExportTheme
{
    /// <summary>The theme the application is shown in when exporting.</summary>
    SameAsApp = 0,

    /// <summary>Always the light colours.</summary>
    Light = 1,

    /// <summary>Always the dark colours.</summary>
    Dark = 2,
}
