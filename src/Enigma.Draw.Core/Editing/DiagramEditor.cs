using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;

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
    private readonly ITextMeasurer _measurer;
    private readonly UndoHistory<DiagramDocument> _history = new();
    private DiagramDocument _saved;
    private string? _lastPasted;
    private int _pasteCount;
    private DiagramDocument? _previewBase;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramEditor"/> class.
    /// </summary>
    /// <param name="document">The document as opened; it is the saved state.</param>
    /// <param name="idFactory">Makes new element ids; <see cref="IdGenerator.NewId"/> by default.</param>
    /// <param name="measurer">
    /// Measures the texts that size UML classifiers; <see cref="ApproximateTextMeasurer"/> by default.
    /// Every document the editor takes on has its classifiers sized to their content.
    /// </param>
    public DiagramEditor(DiagramDocument document, Func<string>? idFactory = null, ITextMeasurer? measurer = null)
    {
        ArgumentNullException.ThrowIfNull(document);

        _measurer = measurer ?? ApproximateTextMeasurer.Instance;

        // Sized before it becomes the saved state: opening a file never makes it dirty.
        Document = UmlNormalizer.Normalize(document, _measurer);
        _saved = Document;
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
    /// Gets the selected connectors, in drawing order.
    /// </summary>
    public IReadOnlyList<Connector> SelectedConnectors => [.. Document.Connectors.Where(connector => Selection.Contains(connector.Id))];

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

        next = UmlNormalizer.Normalize(next, _measurer);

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
        DiagramDocument next = UmlNormalizer.Normalize(editFromBase(start), _measurer);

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
    public Shape AddFromTemplate(ShapeTemplate template, Point2D worldCenter)
    {
        ArgumentNullException.ThrowIfNull(template);

        return AddCentred(ShapeCatalog.Create(template, worldCenter, NewId()));
    }

    /// <summary>
    /// Adds a shape with a new id, centred on a point, as one undo step, and selects it; it cascades
    /// like <see cref="AddFromTemplate"/>.
    /// </summary>
    /// <param name="prototype">The shape; its id and position are replaced.</param>
    /// <param name="worldCenter">Where its centre goes.</param>
    /// <returns>The shape added.</returns>
    public Shape AddCentred(Shape prototype, Point2D worldCenter)
    {
        ArgumentNullException.ThrowIfNull(prototype);

        return AddCentred(prototype with
        {
            Id = NewId(),
            X = GeometryRounding.Round(worldCenter.X - (prototype.Width / 2)),
            Y = GeometryRounding.Round(worldCenter.Y - (prototype.Height / 2)),
        });
    }

    /// <summary>
    /// Changes the glyph of an icon shape, as one undo step. Allowed on a pinned shape: it moves nothing.
    /// </summary>
    /// <param name="id">The shape's id.</param>
    /// <param name="icon">The icon's name.</param>
    /// <param name="weight">Its weight.</param>
    /// <returns><see langword="true"/> when the icon changed.</returns>
    public bool SetIcon(string id, string icon, IconWeight weight)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(icon);

        return Apply(document => document.Shapes.FirstOrDefault(shape => shape.Id == id) is IconShape shape
            && (shape.Icon != icon || shape.Weight != weight)
                ? DocumentEdits.ReplaceShape(document, shape with { Icon = icon, Weight = weight })
                : document);
    }

    private Shape AddCentred(Shape shape)
    {
        while (Document.Shapes.Any(existing => existing.X == shape.X && existing.Y == shape.Y))
        {
            shape = shape with { X = shape.X + CascadeStep, Y = shape.Y + CascadeStep };
        }

        AddShape(shape);

        return shape;
    }

    /// <summary>
    /// Adds a connector above the others, as one undo step, and selects it alone.
    /// </summary>
    /// <param name="connector">The connector.</param>
    public void AddConnector(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);

        Apply(document => DocumentEdits.AddConnector(document, connector));
        Select([connector.Id]);
    }

    /// <summary>
    /// Moves one end of a connector — onto a shape, or to a free point (rounded) — as one undo step.
    /// Refused when it would join a shape to itself or names a missing shape.
    /// </summary>
    /// <param name="id">The connector's id.</param>
    /// <param name="source">Whether it is the source end; else the target end.</param>
    /// <param name="end">The new end.</param>
    /// <returns><see langword="true"/> when the end changed.</returns>
    public bool SetConnectorEnd(string id, bool source, ConnectorEnd end)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(end);

        if (end.ShapeId is null)
        {
            if (end.Point is not { } point)
            {
                return false;
            }

            end = ConnectorEnd.Free(GeometryRounding.Round(point));
        }

        return Apply(document =>
        {
            if (document.Connectors.FirstOrDefault(connector => connector.Id == id) is not { } connector)
            {
                return document;
            }

            ConnectorEnd other = source ? connector.Target : connector.Source;

            if (end.ShapeId is { } shapeId && (other.ShapeId == shapeId || document.Shapes.All(shape => shape.Id != shapeId)))
            {
                return document;
            }

            return DocumentEdits.ReplaceConnector(document, source ? connector with { Source = end } : connector with { Target = end });
        });
    }

    /// <summary>
    /// Changes the content of a UML classifier, as one undo step — none when nothing changed. Allowed
    /// on a pinned classifier: its content is not its place.
    /// </summary>
    /// <param name="id">The classifier's id.</param>
    /// <param name="update">The new classifier, from the current one.</param>
    /// <returns><see langword="true"/> when it changed.</returns>
    public bool UpdateClassifier(string id, Func<UmlClassifierShape, UmlClassifierShape> update)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(update);

        return Apply(document =>
            document.Shapes.FirstOrDefault(shape => shape.Id == id) is UmlClassifierShape classifier
            && update(classifier) is var changed && !SameClassifier(changed, classifier)
                ? DocumentEdits.ReplaceShape(document, changed)
                : document);
    }

    // Records compare lists by reference: compare the lists' items.
    private static bool SameClassifier(UmlClassifierShape a, UmlClassifierShape b)
        => a.Attributes.SequenceEqual(b.Attributes)
           && a.Operations.SequenceEqual(b.Operations)
           && a.Literals.SequenceEqual(b.Literals)
           && (a with { Attributes = b.Attributes, Operations = b.Operations, Literals = b.Literals }).Equals(b);

    /// <summary>
    /// Changes the kind of every selected connector, as one undo step.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool SetConnectorKind(ConnectorKind kind) => UpdateSelectedConnectors(connector => connector with { Kind = kind });

    /// <summary>
    /// Changes the routing of every selected connector, as one undo step.
    /// </summary>
    /// <param name="routing">The routing.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool SetConnectorRouting(ConnectorRouting routing) => UpdateSelectedConnectors(connector => connector with { Routing = routing });

    /// <summary>
    /// Turns every selected connector round — its ends, and its end labels with them — as one undo step.
    /// </summary>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool ReverseConnectors() => UpdateSelectedConnectors(connector => connector with
    {
        Source = connector.Target,
        Target = connector.Source,
        SourceLabel = connector.TargetLabel,
        TargetLabel = connector.SourceLabel,
    });

    /// <summary>
    /// Changes the labels of one connector, as one undo step.
    /// </summary>
    /// <param name="id">The connector's id.</param>
    /// <param name="label">The middle label, or <see langword="null"/> to leave it.</param>
    /// <param name="sourceLabel">The label at the source, or <see langword="null"/> to leave it.</param>
    /// <param name="targetLabel">The label at the target, or <see langword="null"/> to leave it.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool SetConnectorLabels(string id, string? label, string? sourceLabel, string? targetLabel)
    {
        ArgumentNullException.ThrowIfNull(id);

        return Apply(document => document.Connectors.FirstOrDefault(connector => connector.Id == id) is { } connector
            ? DocumentEdits.ReplaceConnector(document, connector with
            {
                Label = label ?? connector.Label,
                SourceLabel = sourceLabel ?? connector.SourceLabel,
                TargetLabel = targetLabel ?? connector.TargetLabel,
            })
            : document);
    }

    private bool UpdateSelectedConnectors(Func<Connector, Connector> update)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document =>
        {
            ImmutableList<Connector> connectors = document.Connectors.ConvertAll(connector =>
                selection.Contains(connector.Id) && update(connector) is var changed && !changed.Equals(connector) ? changed : connector);

            return connectors.SequenceEqual(document.Connectors, ReferenceEqualityComparer.Instance)
                ? document
                : document with { Connectors = connectors };
        });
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
    /// Moves the selected, unpinned shapes, and the free ends of the selected connectors, as one undo step.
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

    /// <summary>The step between consecutive pastes of the same text, in world units.</summary>
    public const double PasteStep = 20;

    /// <summary>
    /// The selection as clipboard text.
    /// </summary>
    /// <returns>The text, or <see langword="null"/> when nothing that can be copied is selected.</returns>
    public string? CopySelection()
    {
        DiagramDocument fragment = DiagramFragment.Extract(Document, Selection);

        return fragment.Shapes.Count == 0 && fragment.Connectors.Count == 0 ? null : DiagramClipboard.Serialize(fragment);
    }

    /// <summary>
    /// The selection as clipboard text, then deleted as one undo step.
    /// </summary>
    /// <returns>The text, or <see langword="null"/> when nothing that can be copied is selected.</returns>
    public string? CutSelection()
    {
        string? text = CopySelection();

        if (text is not null)
        {
            DeleteSelection();
        }

        return text;
    }

    /// <summary>
    /// Pastes clipboard text as one undo step, and selects what it added. Centred on a point when one
    /// is given; else 20 units right and down, a step further for each paste of the same text in a row.
    /// </summary>
    /// <param name="text">The clipboard text.</param>
    /// <param name="worldCenter">Where the fragment's centre goes, or <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the text was a fragment and was pasted.</returns>
    public bool Paste(string? text, Point2D? worldCenter = null)
    {
        if (!DiagramClipboard.TryParse(text, out DiagramDocument fragment))
        {
            return false;
        }

        Point2D offset;

        if (worldCenter is { } center)
        {
            Point2D middle = DiagramBounds.Of(fragment)?.Center ?? center;
            offset = new Point2D(center.X - middle.X, center.Y - middle.Y);
            _lastPasted = null;
        }
        else
        {
            _pasteCount = text == _lastPasted ? _pasteCount + 1 : 1;
            _lastPasted = text;
            offset = new Point2D(PasteStep * _pasteCount, PasteStep * _pasteCount);
        }

        return PasteFragment(fragment, offset);
    }

    /// <summary>
    /// Copies the selection 20 units right and down, without the clipboard, as one undo step, and
    /// selects the copies.
    /// </summary>
    /// <returns><see langword="true"/> when anything was duplicated.</returns>
    public bool DuplicateSelection()
    {
        DiagramDocument fragment = DiagramFragment.Extract(Document, Selection);

        return (fragment.Shapes.Count > 0 || fragment.Connectors.Count > 0) && PasteFragment(fragment, new Point2D(PasteStep, PasteStep));
    }

    private bool PasteFragment(DiagramDocument fragment, Point2D offset)
    {
        ImmutableHashSet<string> added = [];

        bool changed = Apply(document =>
        {
            (DiagramDocument pasted, ImmutableHashSet<string> newIds) = DiagramFragment.Paste(document, fragment, offset, NewId);
            added = newIds;

            return pasted;
        });

        if (changed)
        {
            Select(added);
        }

        return changed;
    }

    /// <summary>
    /// Lines up the selected shapes, as one undo step (see <see cref="ArrangeOperations.Align"/>).
    /// </summary>
    /// <param name="alignment">What to line up.</param>
    /// <returns><see langword="true"/> when anything moved.</returns>
    public bool Align(Alignment alignment)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => ArrangeOperations.Align(document, selection, alignment));
    }

    /// <summary>
    /// Spaces the selected shapes evenly, as one undo step (see <see cref="ArrangeOperations.Distribute"/>).
    /// </summary>
    /// <param name="axis">The direction.</param>
    /// <returns><see langword="true"/> when anything moved.</returns>
    public bool Distribute(DistributeAxis axis)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => ArrangeOperations.Distribute(document, selection, axis));
    }

    /// <summary>
    /// Gets a value indicating whether a connector is attached to one of the selected shapes, so
    /// <see cref="ArrangeConnectionPoints"/> has something to do.
    /// </summary>
    public bool HasConnectionPoints => ConnectionPointOperations.HasConnectionPoints(Document, Selection);

    /// <summary>
    /// Distributes, regroups or frees the connector ends on the selected shapes, as one undo step
    /// (see <see cref="ConnectionPointOperations.Arrange"/>).
    /// </summary>
    /// <param name="mode">What to do.</param>
    /// <returns><see langword="true"/> when any end changed.</returns>
    public bool ArrangeConnectionPoints(ConnectionPointArrangement mode)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => ConnectionPointOperations.Arrange(document, selection, mode));
    }

    /// <summary>
    /// Draws the selected shapes above all others, as one undo step.
    /// </summary>
    /// <returns><see langword="true"/> when the order changed.</returns>
    public bool BringToFront()
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => ArrangeOperations.BringToFront(document, selection));
    }

    /// <summary>
    /// Draws the selected shapes below all others, as one undo step.
    /// </summary>
    /// <returns><see langword="true"/> when the order changed.</returns>
    public bool SendToBack()
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document => ArrangeOperations.SendToBack(document, selection));
    }

    /// <summary>
    /// Pins every selected shape when any is unpinned, else unpins them all, as one undo step.
    /// </summary>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool TogglePinned()
    {
        ImmutableHashSet<string> selection = Selection;
        IReadOnlyList<Shape> shapes = SelectedShapes;

        if (shapes.Count == 0)
        {
            return false;
        }

        bool pin = shapes.Any(shape => !shape.Pinned);

        return Apply(document => ArrangeOperations.SetPinned(document, selection, pin));
    }

    /// <summary>
    /// Gives every selected shape and connector a palette colour, as one undo step.
    /// </summary>
    /// <param name="color">The colour.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool SetColor(ShapeColor color)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document =>
        {
            ImmutableList<Shape> shapes = document.Shapes.ConvertAll(shape =>
                selection.Contains(shape.Id) && shape.Color != color ? shape with { Color = color } : shape);
            ImmutableList<Connector> connectors = document.Connectors.ConvertAll(connector =>
                selection.Contains(connector.Id) && connector.Color != color ? connector with { Color = color } : connector);

            return shapes.SequenceEqual(document.Shapes, ReferenceEqualityComparer.Instance)
                && connectors.SequenceEqual(document.Connectors, ReferenceEqualityComparer.Instance)
                ? document
                : document with { Shapes = shapes, Connectors = connectors };
        });
    }

    /// <summary>
    /// Changes one unpinned shape, as one undo step. The result is rounded and its rotation normalized; it is
    /// refused — nothing changes — when a side is below <see cref="Shape.MinSize"/> or a value is not finite.
    /// </summary>
    /// <param name="id">The shape's id.</param>
    /// <param name="update">The change.</param>
    /// <returns><see langword="true"/> when the shape changed.</returns>
    public bool UpdateShape(string id, Func<Shape, Shape> update)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(update);

        return UpdateShapes([id], update);
    }

    /// <summary>
    /// Changes several shapes the same way, as one undo step. Pinned shapes and unknown ids are skipped.
    /// Each result is rounded and its rotation normalized; a result with a side below
    /// <see cref="Shape.MinSize"/> or a value that is not finite is refused for its shape alone, which
    /// stays as it was while the others change.
    /// </summary>
    /// <param name="ids">The shapes' ids.</param>
    /// <param name="update">The change, applied to each shape.</param>
    /// <returns><see langword="true"/> when any shape changed.</returns>
    public bool UpdateShapes(IEnumerable<string> ids, Func<Shape, Shape> update)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(update);

        ImmutableHashSet<string> targets = [.. ids];

        return Apply(document =>
        {
            DiagramDocument result = document;

            foreach (Shape shape in document.Shapes)
            {
                if (targets.Contains(shape.Id) && !shape.Pinned && Checked(update(shape)) is { } changed)
                {
                    result = DocumentEdits.ReplaceShape(result, changed);
                }
            }

            return result;
        });
    }

    // A changed shape rounded, its rotation in [0, 360); null when it is invalid.
    private static Shape? Checked(Shape changed)
    {
        if (!double.IsFinite(changed.X) || !double.IsFinite(changed.Y) || !double.IsFinite(changed.Width)
            || !double.IsFinite(changed.Height) || !double.IsFinite(changed.Rotation)
            || changed.Width < Shape.MinSize || changed.Height < Shape.MinSize)
        {
            return null;
        }

        double rotation = GeometryRounding.Round(Angles.Normalize(changed.Rotation));

        return changed with
        {
            X = GeometryRounding.Round(changed.X),
            Y = GeometryRounding.Round(changed.Y),
            Width = GeometryRounding.Round(changed.Width),
            Height = GeometryRounding.Round(changed.Height),
            Rotation = rotation >= 360 ? 0 : rotation,
        };
    }

    /// <summary>
    /// Sets the text of a geometric shape, as one undo step.
    /// </summary>
    /// <param name="id">The shape's id.</param>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the text changed.</returns>
    public bool SetText(string id, string text)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(text);

        return Apply(document => document.Shapes.FirstOrDefault(shape => shape.Id == id) is GeometricShape shape && shape.Text != text
            ? DocumentEdits.ReplaceShape(document, shape with { Text = text })
            : document);
    }

    /// <summary>
    /// Sets the font size of every selected geometric shape's text and every selected UML classifier,
    /// pinned ones included, as one undo step; a classifier re-sizes to its content. The size is clamped
    /// to [<see cref="GeometricShape.MinFontSize"/>, <see cref="GeometricShape.MaxFontSize"/>] and rounded;
    /// one that is not finite is refused.
    /// </summary>
    /// <param name="size">The size, in world units.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool SetFontSize(double size)
    {
        if (!double.IsFinite(size))
        {
            return false;
        }

        double clamped = GeometryRounding.Round(Math.Clamp(size, GeometricShape.MinFontSize, GeometricShape.MaxFontSize));

        return RestyleSelectedText(shape => shape with { FontSize = clamped }, classifier => classifier with { FontSize = clamped });
    }

    /// <summary>
    /// Sets the font family of every selected geometric shape's text and every selected UML classifier,
    /// pinned ones included, as one undo step.
    /// </summary>
    /// <param name="family">The family's name; <see langword="null"/> or blank for the default font.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool SetFontFamily(string? family)
    {
        string? name = string.IsNullOrWhiteSpace(family) ? null : family.Trim();

        return RestyleSelectedText(shape => shape with { FontFamily = name }, classifier => classifier with { FontFamily = name });
    }

    // Changes the text style of the selected geometric shapes and classifiers; a font is not a place, so
    // pinned shapes change too. Apply re-sizes the classifiers to their content.
    private bool RestyleSelectedText(Func<GeometricShape, GeometricShape> restyle, Func<UmlClassifierShape, UmlClassifierShape> restyleClassifier)
    {
        ImmutableHashSet<string> selection = Selection;

        return Apply(document =>
        {
            DiagramDocument result = document;

            foreach (Shape shape in document.Shapes)
            {
                if (!selection.Contains(shape.Id))
                {
                    continue;
                }

                Shape? restyled = shape switch
                {
                    GeometricShape geometric => restyle(geometric),
                    UmlClassifierShape classifier => restyleClassifier(classifier),
                    _ => null,
                };

                if (restyled is not null)
                {
                    result = DocumentEdits.ReplaceShape(result, restyled);
                }
            }

            return result;
        });
    }

    /// <summary>
    /// Sets the corner radius of every selected, unpinned rectangle, clamped to half its shorter side, as one undo step.
    /// </summary>
    /// <param name="radius">The radius.</param>
    /// <returns><see langword="true"/> when anything changed.</returns>
    public bool SetCornerRadius(double radius)
    {
        if (!double.IsFinite(radius))
        {
            return false;
        }

        ImmutableHashSet<string> selection = Selection;

        return Apply(document =>
        {
            DiagramDocument result = document;

            foreach (Shape shape in document.Shapes)
            {
                if (selection.Contains(shape.Id) && shape is GeometricShape { Kind: ShapeKind.Rectangle, Pinned: false } rectangle)
                {
                    double clamped = GeometryRounding.Round(Math.Clamp(radius, 0, Math.Min(rectangle.Width, rectangle.Height) / 2));
                    result = DocumentEdits.ReplaceShape(result, rectangle with { CornerRadius = clamped });
                }
            }

            return result;
        });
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
