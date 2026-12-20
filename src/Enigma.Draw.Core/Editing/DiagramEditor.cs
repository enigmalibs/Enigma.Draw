using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The editing state of one document: the current document, its undo history, the document last
/// saved and the selection. Every change goes through here, so undo, dirty tracking and change
/// notification cannot be bypassed.
/// </summary>
/// <remarks>
/// The selection is not part of the history: undoing never replays clicks. After every change of the
/// document it is pruned to the ids that still exist.
/// </remarks>
public sealed class DiagramEditor
{
    /// <summary>
    /// How far a shape added on top of another one at the same position steps aside.
    /// </summary>
    public const double CascadeStep = 16;

    private readonly Func<string> _idFactory;
    private readonly UndoHistory<DiagramDocument> _history = new();
    private DiagramDocument _saved;
    private DiagramDocument? _previewBase;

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
    /// Gets the ids of the selected shapes and connectors.
    /// </summary>
    public ImmutableHashSet<string> Selection { get; private set; } = [];

    /// <summary>
    /// Gets the selected shapes, bottom to top.
    /// </summary>
    public IReadOnlyList<Shape> SelectedShapes => [.. Document.Shapes.Where(shape => Selection.Contains(shape.Id))];

    /// <summary>
    /// Gets a value indicating whether a preview is under way.
    /// </summary>
    public bool IsPreviewing => _previewBase is not null;

    /// <summary>
    /// Applies an edit as one undo step. An edit that returns the same document adds no step. A
    /// preview under way is committed first.
    /// </summary>
    /// <param name="edit">The edit, a pure function of the current document.</param>
    /// <returns><see langword="true"/> when the document changed.</returns>
    public bool Apply(Func<DiagramDocument, DiagramDocument> edit)
    {
        ArgumentNullException.ThrowIfNull(edit);

        CommitPreview();

        DiagramDocument next = edit(Document);

        if (ReferenceEquals(next, Document))
        {
            return false;
        }

        _history.Push(Document);
        SetDocument(next);

        return true;
    }

    /// <summary>
    /// Goes back one step; does nothing when there is none. A preview under way is cancelled instead.
    /// </summary>
    public void Undo()
    {
        if (IsPreviewing)
        {
            CancelPreview();
            return;
        }

        if (!_history.CanUndo)
        {
            return;
        }

        SetDocument(_history.Undo(Document));
    }

    /// <summary>
    /// Goes forward one step; does nothing when there is none. A preview under way is cancelled instead.
    /// </summary>
    public void Redo()
    {
        if (IsPreviewing)
        {
            CancelPreview();
            return;
        }

        if (!_history.CanRedo)
        {
            return;
        }

        SetDocument(_history.Redo(Document));
    }

    /// <summary>
    /// Starts a preview: edits shown live, such as a drag, that become one undo step when committed.
    /// Does nothing when one is already under way.
    /// </summary>
    public void BeginPreview() => _previewBase ??= Document;

    /// <summary>
    /// Shows an edit of the document as it was when the preview began, replacing the previous one.
    /// </summary>
    /// <param name="editFromBase">The edit, a pure function of the preview's starting document.</param>
    /// <exception cref="InvalidOperationException">No preview is under way.</exception>
    public void Preview(Func<DiagramDocument, DiagramDocument> editFromBase)
    {
        ArgumentNullException.ThrowIfNull(editFromBase);

        DiagramDocument start = _previewBase ?? throw new InvalidOperationException("No preview is under way.");
        DiagramDocument next = editFromBase(start);

        if (!ReferenceEquals(next, Document))
        {
            SetDocument(next);
        }
    }

    /// <summary>
    /// Ends the preview, keeping what it shows as one undo step; none when it changed nothing.
    /// </summary>
    public void CommitPreview()
    {
        if (_previewBase is not { } start)
        {
            return;
        }

        _previewBase = null;

        if (!ReferenceEquals(start, Document))
        {
            _history.Push(start);
            OnChanged();
        }
    }

    /// <summary>
    /// Ends the preview, restoring the document as it was when it began.
    /// </summary>
    public void CancelPreview()
    {
        if (_previewBase is not { } start)
        {
            return;
        }

        _previewBase = null;

        if (!ReferenceEquals(start, Document))
        {
            SetDocument(start);
        }
    }

    /// <summary>
    /// Selects exactly these elements; unknown ids are ignored.
    /// </summary>
    /// <param name="ids">The ids of shapes and connectors.</param>
    public void Select(IEnumerable<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);

        SetSelection([.. ids.Where(Exists)]);
    }

    /// <summary>
    /// Adds an element to the selection, or removes it when it is in it.
    /// </summary>
    /// <param name="id">The id of a shape or connector.</param>
    public void ToggleSelection(string id)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (Selection.Contains(id))
        {
            SetSelection(Selection.Remove(id));
        }
        else if (Exists(id))
        {
            SetSelection(Selection.Add(id));
        }
    }

    /// <summary>
    /// Selects nothing.
    /// </summary>
    public void ClearSelection() => SetSelection([]);

    /// <summary>
    /// Selects every shape and connector.
    /// </summary>
    public void SelectAll()
        => SetSelection([.. Document.Shapes.Select(shape => shape.Id), .. Document.Connectors.Select(connector => connector.Id)]);

    /// <summary>
    /// Adds a shape on top of the others, as one undo step, and selects it alone.
    /// </summary>
    /// <param name="shape">The shape.</param>
    public void AddShape(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Apply(document => DocumentEdits.Add(document, shape));
        Select([shape.Id]);
    }

    /// <summary>
    /// Adds a shape from a palette entry, centred on a point, as one undo step, and selects it. While
    /// another shape sits at the very same position, the new one steps 16 units right and down.
    /// </summary>
    /// <param name="template">The palette entry.</param>
    /// <param name="worldCenter">Where its centre goes.</param>
    /// <returns>The shape added.</returns>
    public Shape AddFromTemplate(ShapeTemplate template, Geometry.Point2D worldCenter)
    {
        ArgumentNullException.ThrowIfNull(template);

        Shape shape = ShapeCatalog.Create(template, worldCenter, NewId());

        while (Document.Shapes.Any(existing => existing.X == shape.X && existing.Y == shape.Y))
        {
            shape = shape with { X = shape.X + CascadeStep, Y = shape.Y + CascadeStep };
        }

        AddShape(shape);

        return shape;
    }

    /// <summary>
    /// Deletes the selection, and the connectors attached to its shapes, as one undo step.
    /// </summary>
    /// <returns><see langword="true"/> when anything was deleted.</returns>
    public bool DeleteSelection()
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => DocumentEdits.Delete(document, selection));
    }

    /// <summary>
    /// Moves the selected, unpinned shapes as one undo step.
    /// </summary>
    /// <param name="dx">The horizontal distance.</param>
    /// <param name="dy">The vertical distance.</param>
    /// <returns><see langword="true"/> when anything moved.</returns>
    public bool MoveSelection(double dx, double dy)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => DocumentEdits.Move(document, selection, dx, dy));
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

    /// <summary>
    /// Turns every selected, unpinned shape about its own centre, as one undo step.
    /// </summary>
    /// <param name="deltaDegrees">The angle, clockwise positive.</param>
    /// <returns><see langword="true"/> when anything turned.</returns>
    public bool RotateSelection(double deltaDegrees)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => DocumentEdits.Rotate(document, selection, rotation => rotation + deltaDegrees));
    }

    /// <summary>
    /// Sets the rotation of every selected, unpinned shape back to 0°, as one undo step.
    /// </summary>
    /// <returns><see langword="true"/> when anything turned.</returns>
    public bool ResetRotation()
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => DocumentEdits.Rotate(document, selection, _ => 0));
    }

    private bool Exists(string id)
        => Document.Shapes.Any(shape => shape.Id == id) || Document.Connectors.Any(connector => connector.Id == id);

    private void SetDocument(DiagramDocument document)
    {
        Document = document;

        if (!Selection.IsEmpty)
        {
            HashSet<string> existing = [.. document.Shapes.Select(shape => shape.Id), .. document.Connectors.Select(connector => connector.Id)];

            if (!Selection.IsSubsetOf(existing))
            {
                Selection = Selection.Intersect(existing);
            }
        }

        OnChanged();
    }

    private void SetSelection(ImmutableHashSet<string> selection)
    {
        if (selection.SetEquals(Selection))
        {
            return;
        }

        Selection = selection;
        OnChanged();
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
