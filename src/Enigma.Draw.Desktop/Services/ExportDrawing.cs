using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// What an export draws, as it was when the user asked for it; it is never empty.
/// </summary>
/// <param name="Name">The diagram's name, without an extension.</param>
/// <param name="Document">The elements to draw.</param>
/// <param name="Size">The size of the area they take, in diagram units.</param>
/// <param name="Session">The session they come from, which draws and measures them.</param>
public sealed record ExportDrawing(string Name, DiagramDocument Document, Size2D Size, DiagramSession Session);
