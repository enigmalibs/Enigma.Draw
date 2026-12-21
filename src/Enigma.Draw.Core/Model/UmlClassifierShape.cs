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
}
