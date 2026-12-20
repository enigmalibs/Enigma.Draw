using System;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The editing state of one document: the current document, its undo history and the document last
/// saved. Every change goes through here, so undo, dirty tracking and change notification cannot be
/// bypassed.
/// </summary>
public sealed class DiagramEditor
{
    private readonly Func<string> _idFactory;
    private readonly UndoHistory<DiagramDocument> _history = new();
    private DiagramDocument _saved;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramEditor"/> class.
    /// </summary>
    /// <param name="document">The document as opened; it is the saved state.</param>
    /// <param name="idFactory">Makes new element ids; <see cref="IdGenerator.NewId"/> by default.</param>
    public DiagramEditor(DiagramDocument document, Func<string>? idFactory = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        Document = document;
        _saved = document;
        _idFactory = idFactory ?? IdGenerator.NewId;
    }

    /// <summary>
    /// Raised after every change of the document, of the history or of the saved state.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets the current document.
    /// </summary>
    public DiagramDocument Document { get; private set; }

    /// <summary>
    /// Gets a value indicating whether there is an edit to undo.
    /// </summary>
    public bool CanUndo => _history.CanUndo;

    /// <summary>
    /// Gets a value indicating whether there is an undone edit to redo.
    /// </summary>
    public bool CanRedo => _history.CanRedo;

    /// <summary>
    /// Gets a value indicating whether the document differs from the one last saved.
    /// </summary>
    public bool IsDirty => !ReferenceEquals(Document, _saved);

    /// <summary>
    /// Applies an edit as one undo step. An edit that returns the same document adds no step.
    /// </summary>
    /// <param name="edit">The edit, a pure function of the current document.</param>
    /// <returns><see langword="true"/> when the document changed.</returns>
    public bool Apply(Func<DiagramDocument, DiagramDocument> edit)
    {
        ArgumentNullException.ThrowIfNull(edit);

        DiagramDocument next = edit(Document);

        if (ReferenceEquals(next, Document))
        {
            return false;
        }

        _history.Push(Document);
        Document = next;
        OnChanged();

        return true;
    }

    /// <summary>
    /// Goes back one step; does nothing when there is none.
    /// </summary>
    public void Undo()
    {
        if (!_history.CanUndo)
        {
            return;
        }

        Document = _history.Undo(Document);
        OnChanged();
    }

    /// <summary>
    /// Goes forward one step; does nothing when there is none.
    /// </summary>
    public void Redo()
    {
        if (!_history.CanRedo)
        {
            return;
        }

        Document = _history.Redo(Document);
        OnChanged();
    }

    /// <summary>
    /// Records the current document as the one on disk.
    /// </summary>
    public void MarkSaved()
    {
        _saved = Document;
        OnChanged();
    }

    /// <summary>
    /// A new element id.
    /// </summary>
    /// <returns>The id.</returns>
    public string NewId() => _idFactory();

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
