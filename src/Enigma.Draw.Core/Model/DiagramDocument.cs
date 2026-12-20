using System.Collections.Immutable;

namespace Enigma.Draw.Core.Model;

/// <summary>
/// A whole diagram: its shapes, in z-order, and its connectors. Immutable: every edit produces a new
/// document, so undo is a stack of documents and "dirty" is a reference comparison.
/// </summary>
public sealed record DiagramDocument
{
    /// <summary>
    /// The value of the root <c>"format"</c> property of every diagram file.
    /// </summary>
    public const string FormatName = "enigma-draw";

    /// <summary>
    /// The file-format version this build writes and the newest it reads.
    /// </summary>
    public const int CurrentVersion = 1;

    /// <summary>
    /// Gets an empty diagram.
    /// </summary>
    public static DiagramDocument Empty { get; } = new();

    /// <summary>
    /// Gets the format name; <see cref="FormatName"/> for a diagram.
    /// </summary>
    public string Format { get; init; } = FormatName;

    /// <summary>
    /// Gets the file-format version.
    /// </summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>
    /// Gets the shapes; list order is z-order, the last on top.
    /// </summary>
    public ImmutableList<Shape> Shapes { get; init; } = [];

    /// <summary>
    /// Gets the connectors, drawn above every shape.
    /// </summary>
    public ImmutableList<Connector> Connectors { get; init; } = [];
}
