using System;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// How a shape may be resized.
/// </summary>
public enum ResizeMode
{
    /// <summary>Width and height independently.</summary>
    Free,

    /// <summary>The width only; the height follows the content.</summary>
    HorizontalOnly,

    /// <summary>Both together, keeping the aspect ratio.</summary>
    Uniform,
}

/// <summary>
/// What the editor lets the user do to each kind of shape.
/// </summary>
public static class ShapeCapabilities
{
    /// <summary>
    /// How a shape may be resized.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <returns>Its resize mode.</returns>
    public static ResizeMode GetResizeMode(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        return shape switch
        {
            IconShape => ResizeMode.Uniform,
            UmlClassifierShape => ResizeMode.HorizontalOnly,
            _ => ResizeMode.Free,
        };
    }
}
