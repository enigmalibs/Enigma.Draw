namespace Enigma.Draw.Core.Model;

/// <summary>
/// A line between two ends. Its geometry is computed from the shapes it is attached to; moving a
/// shape never rewrites the connector.
/// </summary>
public sealed record Connector
{
    /// <summary>
    /// Gets the identifier, unique among the document's shapes and connectors.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Gets what the connector means, from which its line style and ends are derived.
    /// </summary>
    public ConnectorKind Kind { get; init; } = ConnectorKind.Arrow;

    /// <summary>
    /// Gets how the line runs.
    /// </summary>
    public ConnectorRouting Routing { get; init; } = ConnectorRouting.Bezier;

    /// <summary>
    /// Gets the end the connector starts from.
    /// </summary>
    public required ConnectorEnd Source { get; init; }

    /// <summary>
    /// Gets the end the connector goes to.
    /// </summary>
    public required ConnectorEnd Target { get; init; }

    /// <summary>
    /// Gets the label drawn at the middle of the line.
    /// </summary>
    public string Label { get; init; } = string.Empty;

    /// <summary>
    /// Gets the label drawn near the source end (a role or a multiplicity).
    /// </summary>
    public string SourceLabel { get; init; } = string.Empty;

    /// <summary>
    /// Gets the label drawn near the target end (a role or a multiplicity).
    /// </summary>
    public string TargetLabel { get; init; } = string.Empty;

    /// <summary>
    /// Gets the palette entry the line is painted in.
    /// </summary>
    public ShapeColor Color { get; init; }
}
