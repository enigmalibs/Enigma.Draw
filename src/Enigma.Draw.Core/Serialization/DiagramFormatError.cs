namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// Why a file could not be read as a diagram.
/// </summary>
public enum DiagramFormatError
{
    /// <summary>The content is not valid JSON, or not the shape of a diagram.</summary>
    Malformed,

    /// <summary>The JSON is not an Enigma Draw diagram (its <c>"format"</c> says otherwise).</summary>
    NotADiagram,

    /// <summary>The file was written by a newer version of the application.</summary>
    NewerVersion,

    /// <summary>The file is larger than the application reads.</summary>
    TooLarge,
}
