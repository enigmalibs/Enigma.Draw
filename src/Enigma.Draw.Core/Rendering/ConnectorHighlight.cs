using System.Collections.Generic;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// Connectors to draw in another colour than their own — the selected ones, on the canvas. Their line,
/// dashes and line ends take the colour; their labels keep the text colour.
/// </summary>
/// <param name="Ids">The ids of the connectors to highlight; other ids are ignored.</param>
/// <param name="Color">The colour they are drawn in.</param>
public sealed record ConnectorHighlight(IReadOnlySet<string> Ids, ColorValue Color);
