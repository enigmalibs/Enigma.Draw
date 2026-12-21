using System.Collections.Immutable;
using Enigma.Draw.Core.Uml;

namespace Enigma.Draw.Core.Model;

/// <summary>
/// A UML class, interface or enumeration: a box split into compartments. Its height is always that
/// of its content, and it is never narrower than its text.
/// </summary>
public sealed record UmlClassifierShape : Shape
{
    /// <summary>The name of a new classifier.</summary>
    public const string DefaultName = "Class";

    /// <summary>
    /// The size of a classifier's member rows unless it says otherwise, in world units; the name, the
    /// keyword, the rows and the paddings scale with it.
    /// </summary>
    public const double DefaultFontSize = 12;

    /// <summary>
    /// Gets what it is.
    /// </summary>
    public UmlClassifierKind Kind { get; init; }

    /// <summary>
    /// Gets a value indicating whether it is an abstract class (name drawn in italics); always
    /// <see langword="false"/> for an interface or an enumeration.
    /// </summary>
    public bool IsAbstract { get; init; }

    /// <summary>
    /// Gets its name.
    /// </summary>
    public string Name { get; init; } = DefaultName;

    /// <summary>
    /// Gets the attributes of a class or an interface.
    /// </summary>
    public ImmutableList<UmlMember> Attributes { get; init; } = [];

    /// <summary>
    /// Gets the operations of a class or an interface.
    /// </summary>
    public ImmutableList<UmlMember> Operations { get; init; } = [];

    /// <summary>
    /// Gets the literals of an enumeration.
    /// </summary>
    public ImmutableList<string> Literals { get; init; } = [];

    /// <summary>
    /// Gets the size of the member and literal rows, in world units, from
    /// <see cref="GeometricShape.MinFontSize"/> to <see cref="GeometricShape.MaxFontSize"/>; the name is
    /// drawn 13/12 of it and the keyword 11/12, and the whole layout scales with it.
    /// </summary>
    public double FontSize { get; init; } = DefaultFontSize;

    /// <summary>
    /// Gets the name of the font family every text of the classifier is set in; <see langword="null"/>
    /// for the default font. A family missing on the machine falls back to the default font.
    /// </summary>
    public string? FontFamily { get; init; }
}
