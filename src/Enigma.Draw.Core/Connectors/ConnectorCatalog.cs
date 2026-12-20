using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Connectors;

/// <summary>
/// A connector kind as the palette, the inspector and the menus offer it.
/// </summary>
/// <param name="Kind">The kind.</param>
/// <param name="Family">Its group.</param>
/// <param name="DisplayName">What the user interface calls it.</param>
public sealed record ConnectorTemplate(ConnectorKind Kind, ConnectorFamily Family, string DisplayName);

/// <summary>
/// The twelve connector kinds, standard first, then UML.
/// </summary>
public static class ConnectorCatalog
{
    /// <summary>
    /// Gets every kind, in the order of the appearance table.
    /// </summary>
    public static IReadOnlyList<ConnectorTemplate> All { get; } =
        [.. Enum.GetValues<ConnectorKind>().Select(kind => new ConnectorTemplate(kind, ConnectorAppearance.FamilyOf(kind), ConnectorAppearance.DisplayNameOf(kind)))];

    /// <summary>
    /// The kinds of one group, in order.
    /// </summary>
    /// <param name="family">The group.</param>
    /// <returns>Its kinds.</returns>
    public static IReadOnlyList<ConnectorTemplate> ByFamily(ConnectorFamily family) => [.. All.Where(template => template.Family == family)];

    /// <summary>
    /// The entry of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its entry.</returns>
    public static ConnectorTemplate Find(ConnectorKind kind) => All.First(template => template.Kind == kind);
}
