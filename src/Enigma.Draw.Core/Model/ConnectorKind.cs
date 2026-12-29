namespace Enigma.Draw.Core.Model;

/// <summary>
/// What a connector means; its line style and line ends are derived from it. Persisted by name.
/// </summary>
public enum ConnectorKind
{
    /// <summary>A plain solid line.</summary>
    Line,

    /// <summary>A solid line with a filled arrow at the target.</summary>
    Arrow,

    /// <summary>A solid line with a filled arrow at both ends.</summary>
    DoubleArrow,

    /// <summary>A plain dashed line.</summary>
    DashedLine,

    /// <summary>A dashed line with a filled arrow at the target.</summary>
    DashedArrow,

    /// <summary>UML association: a plain solid line.</summary>
    Association,

    /// <summary>UML directed association: an open arrow at the target.</summary>
    DirectedAssociation,

    /// <summary>UML generalization: a hollow triangle at the parent.</summary>
    Inheritance,

    /// <summary>UML realization: a dashed line with a hollow triangle at the interface.</summary>
    Implementation,

    /// <summary>UML dependency: a dashed line with an open arrow.</summary>
    Dependency,

    /// <summary>UML aggregation: a hollow diamond at the whole (the source).</summary>
    Aggregation,

    /// <summary>UML composition: a filled diamond at the whole (the source).</summary>
    Composition,
}
