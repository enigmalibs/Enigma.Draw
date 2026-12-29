using System;
using System.Collections.Generic;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// A handle of the selection: one of the eight resize handles, or the rotate handle.
/// </summary>
public enum HandleKind
{
    /// <summary>The top-left corner.</summary>
    TopLeft,

    /// <summary>The middle of the top edge.</summary>
    Top,

    /// <summary>The top-right corner.</summary>
    TopRight,

    /// <summary>The middle of the right edge.</summary>
    Right,

    /// <summary>The bottom-right corner.</summary>
    BottomRight,

    /// <summary>The middle of the bottom edge.</summary>
    Bottom,

    /// <summary>The bottom-left corner.</summary>
    BottomLeft,

    /// <summary>The middle of the left edge.</summary>
    Left,

    /// <summary>The rotate handle, above the top edge.</summary>
    Rotate,

    /// <summary>Adds an attribute to the selected classifier.</summary>
    AddAttribute,

    /// <summary>Adds an operation to the selected classifier.</summary>
    AddOperation,

    /// <summary>Adds a literal to the selected enumeration.</summary>
    AddLiteral,
}

/// <summary>
/// Where a handle is drawn.
/// </summary>
/// <param name="Kind">Which handle.</param>
/// <param name="Screen">Its centre, in screen coordinates.</param>
public readonly record struct HandlePosition(HandleKind Kind, Point2D Screen);

/// <summary>
/// The handles of a selected shape.
/// </summary>
public static class SelectionHandles
{
    /// <summary>How far beyond the top edge the rotate handle sits, in screen pixels.</summary>
    public const double RotateOffset = 24;

    /// <summary>How near a handle the pointer must be to grab it, in screen pixels.</summary>
    public const double DefaultRadius = 7;

    private static readonly (HandleKind Kind, double Fx, double Fy)[] BoxHandles =
    [
        (HandleKind.TopLeft, 0, 0),
        (HandleKind.Top, 0.5, 0),
        (HandleKind.TopRight, 1, 0),
        (HandleKind.Right, 1, 0.5),
        (HandleKind.BottomRight, 1, 1),
        (HandleKind.Bottom, 0.5, 1),
        (HandleKind.BottomLeft, 0, 1),
        (HandleKind.Left, 0, 0.5),
    ];

    /// <summary>
    /// Gets a value indicating whether a handle is a corner.
    /// </summary>
    /// <param name="kind">The handle.</param>
    /// <returns>Whether it is a corner.</returns>
    public static bool IsCorner(HandleKind kind)
        => kind is HandleKind.TopLeft or HandleKind.TopRight or HandleKind.BottomRight or HandleKind.BottomLeft;

    /// <summary>
    /// The handles of a shape: the resize handles its <see cref="ResizeMode"/> allows on its rotated box,
    /// then the rotate handle beyond the top edge along the shape's own "up".
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="viewport">The viewport it is seen through.</param>
    /// <returns>The handles.</returns>
    public static IReadOnlyList<HandlePosition> For(Shape shape, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(viewport);

        ResizeMode mode = ShapeCapabilities.GetResizeMode(shape);
        Matrix2D toWorld = ShapeBounds.LocalToWorld(shape);
        List<HandlePosition> handles = [];

        foreach ((HandleKind kind, double fx, double fy) in BoxHandles)
        {
            bool offered = mode switch
            {
                ResizeMode.Uniform => IsCorner(kind),
                ResizeMode.HorizontalOnly => kind is HandleKind.Left or HandleKind.Right,
                _ => true,
            };

            if (offered)
            {
                handles.Add(new HandlePosition(kind, viewport.ToScreen(toWorld.Transform(new Point2D(fx * shape.Width, fy * shape.Height)))));
            }
        }

        Point2D topCentre = viewport.ToScreen(toWorld.Transform(new Point2D(shape.Width / 2, 0)));
        Point2D up = toWorld.TransformVector(new Point2D(0, -1)).Normalized();
        handles.Add(new HandlePosition(HandleKind.Rotate, topCentre + (up * RotateOffset)));

        return handles;
    }

    /// <summary>
    /// The handle nearest a screen point, within a radius.
    /// </summary>
    /// <param name="handles">The handles.</param>
    /// <param name="screen">The point.</param>
    /// <param name="radius">How near the point must be.</param>
    /// <returns>The handle, or <see langword="null"/> when none is near enough.</returns>
    public static HandleKind? HandleAt(IReadOnlyList<HandlePosition> handles, Point2D screen, double radius = DefaultRadius)
    {
        ArgumentNullException.ThrowIfNull(handles);

        HandleKind? nearest = null;
        double best = radius;

        foreach (HandlePosition handle in handles)
        {
            double distance = handle.Screen.DistanceTo(screen);

            if (distance <= best)
            {
                best = distance;
                nearest = handle.Kind;
            }
        }

        return nearest;
    }
}
