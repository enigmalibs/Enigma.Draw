using System;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// Everything one open diagram needs: its editor, the renderer that draws it, and its viewport.
/// </summary>
public sealed class DiagramSession
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramSession"/> class.
    /// </summary>
    /// <param name="editor">The document and its history.</param>
    /// <param name="measurer">Measures text, for the renderer and for layout.</param>
    public DiagramSession(DiagramEditor editor, ITextMeasurer measurer)
    {
        Editor = editor ?? throw new ArgumentNullException(nameof(editor));
        Measurer = measurer ?? throw new ArgumentNullException(nameof(measurer));
        Renderer = new DiagramRenderer(measurer);
        Interaction = new InteractionController(this);
    }

    /// <summary>
    /// Gets the document and its history.
    /// </summary>
    public DiagramEditor Editor { get; }

    /// <summary>
    /// Gets what measures text.
    /// </summary>
    public ITextMeasurer Measurer { get; }

    /// <summary>
    /// Gets what draws the document.
    /// </summary>
    public DiagramRenderer Renderer { get; }

    /// <summary>
    /// Gets the part of the document shown, kept per document.
    /// </summary>
    public Viewport Viewport { get; } = new();

    /// <summary>
    /// Gets what turns pointer and keyboard input into edits of this document.
    /// </summary>
    public InteractionController Interaction { get; }

    /// <summary>
    /// Raised when <see cref="ActiveConnectorKind"/> or <see cref="ActiveRouting"/> changes.
    /// </summary>
    public event EventHandler? ActiveConnectorChanged;

    /// <summary>
    /// Gets or sets the kind of the connectors drawn from a shape's connection handles.
    /// </summary>
    public ConnectorKind ActiveConnectorKind
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                ActiveConnectorChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    } = ConnectorKind.Arrow;

    /// <summary>
    /// Gets or sets the routing of the connectors drawn from a shape's connection handles.
    /// </summary>
    public ConnectorRouting ActiveRouting
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                ActiveConnectorChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    } = ConnectorRouting.Bezier;
}
