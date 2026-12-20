using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// A connection handle: where a connector can be drawn from one side of a shape.
/// </summary>
/// <param name="Side">The side.</param>
/// <param name="Screen">Its centre, in screen coordinates.</param>
public readonly record struct ConnectionHandle(AnchorSide Side, Point2D Screen);

/// <summary>
/// A handle on one end of the selected connector.
/// </summary>
/// <param name="IsSource">Whether it is the source end; else the target end.</param>
/// <param name="Screen">Its centre, in screen coordinates.</param>
public readonly record struct ConnectorEndHandle(bool IsSource, Point2D Screen);

/// <summary>
/// The connection handles of a shape, and the side a dragged connector end snaps to.
/// </summary>
public static class ConnectionHandles
{
    /// <summary>How far, in screen pixels, a handle sits outside its anchor.</summary>
    public const double Offset = 14;

    /// <summary>How close, in screen pixels, a dragged end must come to an anchor to snap to its side.</summary>
    public const double SnapDistance = 12;

    /// <summary>How close, in screen pixels, a press must land to a handle to take it.</summary>
    public const double HitRadius = 7;

    private static readonly AnchorSide[] Sides = [AnchorSide.Top, AnchorSide.Right, AnchorSide.Bottom, AnchorSide.Left];

    /// <summary>
    /// The four handles of a shape, each just outside the anchor of its side.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="viewport">The view.</param>
    /// <returns>Top, right, bottom and left.</returns>
    public static IReadOnlyList<ConnectionHandle> For(Shape shape, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(viewport);

        return [.. Sides.Select(side => new ConnectionHandle(
            side,
            viewport.ToScreen(ConnectorGeometry.AnchorPoint(shape, side)) + (ConnectorGeometry.OutwardDirection(shape, side) * Offset)))];
    }

    /// <summary>
    /// The handle under a point.
    /// </summary>
    /// <param name="handles">The handles.</param>
    /// <param name="screen">The point, in screen coordinates.</param>
    /// <param name="radius">How close counts.</param>
    /// <returns>The side of the nearest handle in reach, or <see langword="null"/>.</returns>
    public static AnchorSide? HandleAt(IReadOnlyList<ConnectionHandle> handles, Point2D screen, double radius = HitRadius)
    {
        ArgumentNullException.ThrowIfNull(handles);

        AnchorSide? best = null;
        double bestDistance = radius;

        foreach (ConnectionHandle handle in handles)
        {
            double distance = (handle.Screen - screen).Length;

            if (distance <= bestDistance)
            {
                best = handle.Side;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>
    /// The side a connector end dropped on a shape attaches to: the side whose anchor is within
    /// <see cref="SnapDistance"/> of the point, else <see cref="AnchorSide.Auto"/>.
    /// </summary>
    /// <param name="shape">The shape.</param>
    /// <param name="viewport">The view.</param>
    /// <param name="screen">The point, in screen coordinates.</param>
    /// <returns>The side.</returns>
    public static AnchorSide SnapSide(Shape shape, Viewport viewport, Point2D screen)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(viewport);

        AnchorSide best = AnchorSide.Auto;
        double bestDistance = SnapDistance;

        foreach (AnchorSide side in Sides)
        {
            double distance = (viewport.ToScreen(ConnectorGeometry.AnchorPoint(shape, side)) - screen).Length;

            if (distance <= bestDistance)
            {
                best = side;
                bestDistance = distance;
            }
        }

        return best;
    }
}
