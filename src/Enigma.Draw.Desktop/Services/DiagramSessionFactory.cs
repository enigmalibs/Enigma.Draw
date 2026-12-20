using System;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Makes the session of a newly opened document.
/// </summary>
public sealed class DiagramSessionFactory
{
    /// <summary>
    /// A session over a document as it was opened (its saved state).
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The session.</returns>
    public DiagramSession Create(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return new DiagramSession(new DiagramEditor(document));
    }
}
