using System;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// Converts a <see cref="DiagramDocument"/> to and from its JSON file format (version 1).
/// </summary>
/// <remarks>
/// Indented, LF-only, camelCase JSON with enums as camelCase strings, so a file diffs well under
/// version control. Reading treats the text as untrusted: the envelope is checked before the body is
/// bound, and the result goes through <see cref="DiagramValidator.Normalize(DiagramDocument)"/>.
/// </remarks>
public static class DiagramSerializer
{
    /// <summary>
    /// Gets the options every diagram JSON is written and read with.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    /// <summary>
    /// Writes a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The JSON text, ending with one <c>\n</c>.</returns>
    public static string Serialize(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return JsonSerializer.Serialize(document, Options) + "\n";
    }

    /// <summary>
    /// Reads a document.
    /// </summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The document, normalized.</returns>
    /// <exception cref="DiagramFormatException">The text is not a diagram this version can read.</exception>
    public static DiagramDocument Deserialize(string json) => Deserialize(json, DiagramDocument.FormatName);

    /// <summary>
    /// Reads a document whose root <c>"format"</c> is <paramref name="formatName"/>.
    /// </summary>
    /// <param name="json">The JSON text.</param>
    /// <param name="formatName">The format name the root must carry.</param>
    /// <returns>The document, normalized.</returns>
    /// <exception cref="DiagramFormatException">The text is not a document of that format this version can read.</exception>
    internal static DiagramDocument Deserialize(string json, string formatName)
    {
        ArgumentNullException.ThrowIfNull(json);

        try
        {
            using JsonDocument parsed = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = Options.MaxDepth });
            JsonElement root = parsed.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("format", out JsonElement format)
                || format.ValueKind != JsonValueKind.String
                || !string.Equals(format.GetString(), formatName, StringComparison.Ordinal))
            {
                throw new DiagramFormatException(DiagramFormatError.NotADiagram, "The file is not an Enigma Draw diagram.");
            }

            if (!root.TryGetProperty("version", out JsonElement versionElement)
                || !versionElement.TryGetInt32(out int version)
                || version < 1)
            {
                throw new DiagramFormatException(DiagramFormatError.Malformed, "The diagram's version is missing or invalid.");
            }

            if (version > DiagramDocument.CurrentVersion)
            {
                throw new DiagramFormatException(
                    DiagramFormatError.NewerVersion,
                    $"The diagram was written by a newer version of {AppInfo.DisplayName} (format version {version}).");
            }

            DiagramDocument document = root.Deserialize<DiagramDocument>(Options)
                ?? throw new DiagramFormatException(DiagramFormatError.Malformed, "The diagram is empty.");

            return DiagramValidator.Normalize(document);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException or FormatException)
        {
            throw new DiagramFormatException(DiagramFormatError.Malformed, $"The diagram could not be read: {exception.Message}", exception);
        }
    }

    private static JsonSerializerOptions CreateOptions()
    {
        JsonSerializerOptions options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            NewLine = "\n",
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            MaxDepth = 32,

            // A hand-edited file may put "type" after the other properties of a shape.
            AllowOutOfOrderMetadataProperties = true,

            // Non-ASCII text stays readable in the file; the file is never embedded in HTML.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,

            // C# `required` is for code; a file missing an id loads, and the validator drops the element.
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { MakeNothingRequired } },
        };

        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        options.MakeReadOnly();

        return options;
    }

    private static void MakeNothingRequired(JsonTypeInfo typeInfo)
    {
        foreach (JsonPropertyInfo property in typeInfo.Properties)
        {
            property.IsRequired = false;
        }
    }
}
