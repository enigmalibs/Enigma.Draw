using System;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Makes the session of a newly opened document.
/// </summary>
public sealed class DiagramSessionFactory
{
    private readonly ITextMeasurer _measurer;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramSessionFactory"/> class.
    /// </summary>
    /// <param name="measurer">Measures text, shared by every session.</param>
    public DiagramSessionFactory(ITextMeasurer measurer)
        => _measurer = measurer ?? throw new ArgumentNullException(nameof(measurer));

    /// <summary>
    /// A session over a document as it was opened (its saved state).
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The session.</returns>
    public DiagramSession Create(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        return new DiagramSession(new DiagramEditor(document, measurer: _measurer), _measurer);
    }
}
