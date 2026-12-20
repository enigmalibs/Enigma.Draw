using System;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// Everything one open document carries besides its file: the editor today, and the viewport and the
/// interaction state as they are added.
/// </summary>
public sealed class DiagramSession
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramSession"/> class.
    /// </summary>
    /// <param name="editor">The document's editor.</param>
    public DiagramSession(DiagramEditor editor)
        => Editor = editor ?? throw new ArgumentNullException(nameof(editor));

    /// <summary>
    /// Gets the document's editor.
    /// </summary>
    public DiagramEditor Editor { get; }
}
