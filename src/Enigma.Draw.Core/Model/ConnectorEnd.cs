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
    /// Gets where along its side an attached end sits, from 0 to 1 — left to right along the top and
    /// bottom, top to bottom along the left and right, in the shape's own frame — or
    /// <see langword="null"/> for the side's usual anchor. Only meaningful on a fixed
    /// <see cref="Side"/>: the end then stays at that point of the outline when the shape moves,
    /// resizes or turns.
    /// </summary>
    public double? Position { get; init; }

    /// <summary>
    /// An end attached to a shape.
    /// </summary>
    /// <param name="shapeId">The shape.</param>
    /// <param name="side">The side.</param>
    /// <param name="position">Where along the side, from 0 to 1, or <see langword="null"/> for its usual anchor.</param>
    /// <returns>The end.</returns>
    public static ConnectorEnd Attached(string shapeId, AnchorSide side = AnchorSide.Auto, double? position = null)
        => new() { ShapeId = shapeId, Side = side, Position = position };

    /// <summary>
    /// A free end.
    /// </summary>
    /// <param name="point">Where it is.</param>
    /// <returns>The end.</returns>
    public static ConnectorEnd Free(Point2D point) => new() { Point = point };
}
