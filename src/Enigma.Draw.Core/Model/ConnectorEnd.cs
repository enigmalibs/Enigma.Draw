using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Model;

/// <summary>
/// One end of a connector: attached to a shape, or free at a point.
/// </summary>
public sealed record ConnectorEnd
{
    /// <summary>
    /// Gets the shape the end is attached to, or <see langword="null"/> for a free end.
    /// </summary>
    public string? ShapeId { get; init; }

    /// <summary>
    /// Gets the side of the shape the end is attached to.
    /// </summary>
    public AnchorSide Side { get; init; }

    /// <summary>
    /// Gets the position of a free end, in world units; ignored when <see cref="ShapeId"/> is set.
    /// </summary>
    public Point2D? Point { get; init; }

    /// <summary>
    /// An end attached to a shape.
    /// </summary>
    /// <param name="shapeId">The shape.</param>
    /// <param name="side">The side.</param>
    /// <returns>The end.</returns>
    public static ConnectorEnd Attached(string shapeId, AnchorSide side = AnchorSide.Auto)
        => new() { ShapeId = shapeId, Side = side };

    /// <summary>
    /// A free end.
    /// </summary>
    /// <param name="point">Where it is.</param>
    /// <returns>The end.</returns>
    public static ConnectorEnd Free(Point2D point) => new() { Point = point };
}
