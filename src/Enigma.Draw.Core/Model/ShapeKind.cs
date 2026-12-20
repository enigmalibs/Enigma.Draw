namespace Enigma.Draw.Core.Model;

/// <summary>
/// The outline of a <see cref="GeometricShape"/>. Persisted by name.
/// </summary>
public enum ShapeKind
{
    /// <summary>A rectangle, optionally with rounded corners.</summary>
    Rectangle,

    /// <summary>An ellipse inscribed in the box.</summary>
    Ellipse,

    /// <summary>A diamond touching the middle of each side.</summary>
    Diamond,

    /// <summary>An isosceles triangle pointing up.</summary>
    Triangle,

    /// <summary>A parallelogram leaning right.</summary>
    Parallelogram,

    /// <summary>A trapezoid, narrower at the top.</summary>
    Trapezoid,

    /// <summary>A hexagon with pointed left and right ends.</summary>
    Hexagon,

    /// <summary>A cylinder seen from the side (a database).</summary>
    Cylinder,

    /// <summary>A page with a wavy bottom edge.</summary>
    Document,

    /// <summary>A rectangle with double vertical sides.</summary>
    PredefinedProcess,

    /// <summary>A stadium (fully rounded ends).</summary>
    Terminator,

    /// <summary>A page with a folded top-right corner.</summary>
    Note,

    /// <summary>Text alone; the box is only a hit area and is never painted.</summary>
    Text,
}
