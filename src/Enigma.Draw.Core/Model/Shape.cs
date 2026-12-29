using System.Text.Json.Serialization;
using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Model;

/// <summary>
/// An element placed on the canvas. Immutable: an edit produces a new instance.
/// </summary>
/// <remarks>
/// The box (<see cref="X"/>, <see cref="Y"/>, <see cref="Width"/>, <see cref="Height"/>) is the shape's
/// bounds before rotation; <see cref="Rotation"/> turns it clockwise about its centre. In a file the
/// concrete type is named by the <c>"type"</c> property; the common properties are written first.
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(GeometricShape), "shape")]
[JsonDerivedType(typeof(IconShape), "icon")]
[JsonDerivedType(typeof(UmlClassifierShape), "umlClassifier")]
public abstract record Shape
{
    /// <summary>
    /// The smallest width or height a shape may have, in world units.
    /// </summary>
    public const double MinSize = 10;

    /// <summary>
    /// Gets the identifier, unique among the document's shapes and connectors.
    /// </summary>
    [JsonPropertyOrder(-8)]
    public required string Id { get; init; }

    /// <summary>
    /// Gets the left edge of the unrotated box.
    /// </summary>
    [JsonPropertyOrder(-7)]
    public double X { get; init; }

    /// <summary>
    /// Gets the top edge of the unrotated box.
    /// </summary>
    [JsonPropertyOrder(-6)]
    public double Y { get; init; }

    /// <summary>
    /// Gets the width of the unrotated box.
    /// </summary>
    [JsonPropertyOrder(-5)]
    public double Width { get; init; } = 120;

    /// <summary>
    /// Gets the height of the unrotated box.
    /// </summary>
    [JsonPropertyOrder(-4)]
    public double Height { get; init; } = 60;

    /// <summary>
    /// Gets the rotation in degrees, clockwise about the centre, in <c>[0, 360)</c>.
    /// </summary>
    [JsonPropertyOrder(-3)]
    public double Rotation { get; init; }

    /// <summary>
    /// Gets the palette entry the shape is painted in.
    /// </summary>
    [JsonPropertyOrder(-2)]
    public ShapeColor Color { get; init; }

    /// <summary>
    /// Gets a value indicating whether the shape is locked in place: not moved, resized or rotated.
    /// </summary>
    [JsonPropertyOrder(-1)]
    public bool Pinned { get; init; }

    /// <summary>
    /// Gets the unrotated box.
    /// </summary>
    [JsonIgnore]
    public Rect2D Bounds => new(X, Y, Width, Height);

    /// <summary>
    /// Gets the centre of the box, which rotation leaves in place.
    /// </summary>
    [JsonIgnore]
    public Point2D Center => new(X + (Width / 2), Y + (Height / 2));
}
