namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// What a diagram file is to the operating system and to the file pickers.
/// </summary>
public static class DiagramFileType
{
    /// <summary>
    /// The file extension, with its dot.
    /// </summary>
    public const string Extension = ".edraw";

    /// <summary>
    /// The MIME type a file association registers.
    /// </summary>
    public const string MimeType = "application/x-enigma-draw";

    /// <summary>
    /// The name of the file type, as a picker's filter shows it.
    /// </summary>
    public const string DisplayName = "Enigma Draw diagram";

    /// <summary>
    /// The largest file that is read, in bytes (32 MiB).
    /// </summary>
    public const long MaximumBytes = 32 * 1024 * 1024;
}
