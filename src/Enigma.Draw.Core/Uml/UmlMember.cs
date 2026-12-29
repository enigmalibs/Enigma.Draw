namespace Enigma.Draw.Core.Uml;

/// <summary>
/// What a UML classifier is.
/// </summary>
public enum UmlClassifierKind
{
    /// <summary>A class: name, attributes, operations.</summary>
    Class,

    /// <summary>An interface: <c>«interface»</c>, name, attributes, operations.</summary>
    Interface,

    /// <summary>An enumeration: <c>«enumeration»</c>, name, literals.</summary>
    Enumeration,
}

/// <summary>
/// Who may use a member.
/// </summary>
public enum UmlVisibility
{
    /// <summary>Not stated: no symbol.</summary>
    None,

    /// <summary><c>+</c></summary>
    Public,

    /// <summary><c>-</c></summary>
    Private,

    /// <summary><c>#</c></summary>
    Protected,

    /// <summary><c>~</c></summary>
    Package,
}

/// <summary>
/// An attribute or an operation of a classifier.
/// </summary>
public sealed record UmlMember
{
    /// <summary>
    /// Gets who may use it.
    /// </summary>
    public UmlVisibility Visibility { get; init; }

    /// <summary>
    /// Gets what follows the visibility, as typed: <c>name: Type</c>, or <c>name(p: T): R</c> for an operation.
    /// </summary>
    public string Signature { get; init; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether it belongs to the classifier rather than its instances (drawn underlined).
    /// </summary>
    public bool IsStatic { get; init; }

    /// <summary>
    /// Gets a value indicating whether it has no implementation here (drawn in italics).
    /// </summary>
    public bool IsAbstract { get; init; }
}
