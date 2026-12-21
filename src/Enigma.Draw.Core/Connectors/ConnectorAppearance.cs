using System;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Connectors;

/// <summary>
/// What is drawn at one end of a connector.
/// </summary>
public enum ConnectorCap
{
    /// <summary>Nothing: the line ends there.</summary>
    None,

    /// <summary>A solid arrowhead.</summary>
    FilledArrow,

    /// <summary>Two strokes, like a "&gt;".</summary>
    OpenArrow,

    /// <summary>An outlined triangle (UML generalization).</summary>
    HollowTriangle,

    /// <summary>An outlined diamond (UML aggregation).</summary>
    HollowDiamond,

    /// <summary>A solid diamond (UML composition).</summary>
    FilledDiamond,
}

/// <summary>
/// The palette group a connector kind belongs to.
/// </summary>
public enum ConnectorFamily
{
    /// <summary>Lines and arrows.</summary>
    Standard,

    /// <summary>UML relationships.</summary>
    Uml,
}

/// <summary>
/// How a connector kind is drawn: its line and its two ends. Derived from the kind, never stored.
/// </summary>
/// <param name="Dash">The line's dash.</param>
/// <param name="SourceCap">The end at the source.</param>
/// <param name="TargetCap">The end at the target.</param>
public sealed record ConnectorAppearance(StrokeDash Dash, ConnectorCap SourceCap, ConnectorCap TargetCap)
{
    /// <summary>
    /// The appearance of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its appearance; an unknown kind is a plain line.</returns>
    public static ConnectorAppearance For(ConnectorKind kind) => kind switch
    {
        ConnectorKind.Arrow => new(StrokeDash.Solid, ConnectorCap.None, ConnectorCap.FilledArrow),
        ConnectorKind.DoubleArrow => new(StrokeDash.Solid, ConnectorCap.FilledArrow, ConnectorCap.FilledArrow),
        ConnectorKind.DashedLine => new(StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.None),
        ConnectorKind.DashedArrow => new(StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.FilledArrow),
        ConnectorKind.DirectedAssociation => new(StrokeDash.Solid, ConnectorCap.None, ConnectorCap.OpenArrow),
        ConnectorKind.Inheritance => new(StrokeDash.Solid, ConnectorCap.None, ConnectorCap.HollowTriangle),
        ConnectorKind.Implementation => new(StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.HollowTriangle),
        ConnectorKind.Dependency => new(StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.OpenArrow),
        ConnectorKind.Aggregation => new(StrokeDash.Solid, ConnectorCap.HollowDiamond, ConnectorCap.None),
        ConnectorKind.Composition => new(StrokeDash.Solid, ConnectorCap.FilledDiamond, ConnectorCap.None),
        _ => new(StrokeDash.Solid, ConnectorCap.None, ConnectorCap.None), // Line, Association.
    };

    /// <summary>
    /// The palette group of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its group.</returns>
    public static ConnectorFamily FamilyOf(ConnectorKind kind)
        => kind >= ConnectorKind.Association ? ConnectorFamily.Uml : ConnectorFamily.Standard;

    /// <summary>
    /// What the user interface calls a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its name, e.g. <c>Directed association</c>.</returns>
    public static string DisplayNameOf(ConnectorKind kind) => kind switch
    {
        ConnectorKind.Line => "Line",
        ConnectorKind.Arrow => "Arrow",
        ConnectorKind.DoubleArrow => "Double arrow",
        ConnectorKind.DashedLine => "Dashed line",
        ConnectorKind.DashedArrow => "Dashed arrow",
        ConnectorKind.Association => "Association",
        ConnectorKind.DirectedAssociation => "Directed association",
        ConnectorKind.Inheritance => "Inheritance",
        ConnectorKind.Implementation => "Implementation",
        ConnectorKind.Dependency => "Dependency",
        ConnectorKind.Aggregation => "Aggregation",
        ConnectorKind.Composition => "Composition",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };
}
