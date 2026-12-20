using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// What a context menu was asked for.
/// </summary>
public enum ContextTargetKind
{
    /// <summary>Empty canvas.</summary>
    Canvas,

    /// <summary>A shape; the selection is what the menu acts on.</summary>
    Shape,

    /// <summary>A connector.</summary>
    Connector,
}

/// <summary>
/// A request for a context menu.
/// </summary>
/// <param name="Kind">What is under the pointer.</param>
/// <param name="ElementId">The shape or connector, or <see langword="null"/> for the canvas.</param>
/// <param name="World">Where, in world units: shapes added from the menu land there.</param>
public sealed record ContextTarget(ContextTargetKind Kind, string? ElementId, Point2D World);
