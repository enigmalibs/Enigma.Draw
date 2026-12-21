using System;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// Which text of an element is edited in place.
/// </summary>
public enum TextEditPart
{
    /// <summary>The label of a geometric shape.</summary>
    ShapeText,

    /// <summary>The middle label of a connector, on one line.</summary>
    ConnectorLabel,

    /// <summary>The name of a UML classifier.</summary>
    UmlName,

    /// <summary>An attribute of a UML classifier, typed as one line.</summary>
    UmlAttribute,

    /// <summary>An operation of a UML classifier, typed as one line.</summary>
    UmlOperation,

    /// <summary>A literal of a UML enumeration.</summary>
    UmlLiteral,
}

/// <summary>
/// Why an inline edit was committed.
/// </summary>
public enum CommitReason
{
    /// <summary><c>Enter</c>.</summary>
    Enter,

    /// <summary><c>Tab</c>: go on to the next field.</summary>
    Tab,

    /// <summary>The editor lost the focus, or the view moved.</summary>
    FocusLost,
}

/// <summary>
/// A text edited in place.
/// </summary>
/// <param name="ElementId">The element's id.</param>
/// <param name="Part">Which of its texts.</param>
/// <param name="Index">Which item of a list part; -1 when the part is not a list.</param>
/// <param name="IsNew">Whether the text was just created and is removed when left empty.</param>
public sealed record TextEditTarget(string ElementId, TextEditPart Part, int Index = -1, bool IsNew = false);

/// <summary>
/// Reads and writes the texts edited in place.
/// </summary>
public static class TextEditing
{
    /// <summary>The width of the box a connector label is edited in, in world units.</summary>
    public const double LabelEditorWidth = 140;

    /// <summary>The height of the box a connector label is edited in, in world units.</summary>
    public const double LabelEditorHeight = 28;

    /// <summary>
    /// The text as it is now.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="target">The text.</param>
    /// <returns>The text; empty when the element is gone.</returns>
    public static string GetText(DiagramDocument document, TextEditTarget target)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(target);

        if (target.IsNew)
        {
            return string.Empty;
        }

        return target.Part switch
        {
            TextEditPart.ConnectorLabel => FindConnector(document, target)?.Label ?? string.Empty,
            TextEditPart.UmlName => (Find(document, target) as UmlClassifierShape)?.Name ?? string.Empty,
            TextEditPart.UmlAttribute => Find(document, target) is UmlClassifierShape { Attributes: var list } && Has(list, target.Index) ? UmlMemberText.Format(list[target.Index]) : string.Empty,
            TextEditPart.UmlOperation => Find(document, target) is UmlClassifierShape { Operations: var list } && Has(list, target.Index) ? UmlMemberText.Format(list[target.Index]) : string.Empty,
            TextEditPart.UmlLiteral => Find(document, target) is UmlClassifierShape { Literals: var list } && Has(list, target.Index) ? list[target.Index] : string.Empty,
            _ => Find(document, target) is GeometricShape shape ? shape.Text : string.Empty,
        };
    }

    /// <summary>
    /// Where the editor goes, in world units.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="target">The text.</param>
    /// <returns>The area; empty when the element is gone.</returns>
    public static Rect2D GetWorldBounds(DiagramSession session, TextEditTarget target)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(target);

        if (target.Part == TextEditPart.ConnectorLabel)
        {
            DiagramDocument document = session.Editor.Document;

            return FindConnector(document, target) is { } connector && ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route)
                ? new Rect2D(route.PointAt(0.5).X - (LabelEditorWidth / 2), route.PointAt(0.5).Y - (LabelEditorHeight / 2), LabelEditorWidth, LabelEditorHeight)
                : default;
        }

        if (IsUml(target.Part))
        {
            return Find(session.Editor.Document, target) is UmlClassifierShape classifier ? UmlBounds(classifier, session.Measurer, target) : default;
        }

        return Find(session.Editor.Document, target) is { } shape ? ShapeBounds.WorldAabb(shape) : default;
    }

    /// <summary>
    /// The size of the text an editor edits, at 100 %, before an element's own font: a shape's and a
    /// classifier's own sizes are in <see cref="FontOf"/>.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>Its default font size, in world units.</returns>
    public static double FontSizeOf(TextEditPart part) => part switch
    {
        TextEditPart.ConnectorLabel => DiagramRenderer.ConnectorLabelFontSize,
        TextEditPart.UmlName => UmlClassifierLayout.NameFontSize,
        TextEditPart.UmlAttribute or TextEditPart.UmlOperation or TextEditPart.UmlLiteral => UmlClassifierLayout.MemberFontSize,
        _ => DiagramRenderer.ShapeFontSize,
    };

    /// <summary>
    /// How the text an editor edits is set, at 100 %: a shape's text and a classifier's rows in their
    /// own size and family, a connector label in its fixed size and the default font.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="target">The text.</param>
    /// <returns>Its style.</returns>
    public static TextStyle FontOf(DiagramDocument document, TextEditTarget target)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(target);

        return (target.Part, Find(document, target)) switch
        {
            (TextEditPart.ShapeText, GeometricShape shape) => DiagramRenderer.TextStyleOf(shape),
            (TextEditPart.UmlName, UmlClassifierShape classifier) => UmlClassifierLayout.NameStyle(classifier),
            (TextEditPart.UmlAttribute or TextEditPart.UmlOperation or TextEditPart.UmlLiteral, UmlClassifierShape classifier) => UmlClassifierLayout.MemberStyle(classifier),
            _ => new TextStyle(FontSizeOf(target.Part)),
        };
    }

    /// <summary>
    /// Whether a part belongs to a UML classifier.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns><see langword="true"/> for the name, a member and a literal.</returns>
    public static bool IsUml(TextEditPart part) => part is TextEditPart.UmlName or TextEditPart.UmlAttribute or TextEditPart.UmlOperation or TextEditPart.UmlLiteral;

    /// <summary>
    /// Writes an edited text as one undo step (none when it is unchanged).
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="target">The text.</param>
    /// <param name="text">Its new value.</param>
    /// <param name="reason">Why the edit ended.</param>
    /// <returns>The next text to edit, or <see langword="null"/> to close the editor.</returns>
    public static TextEditTarget? Commit(DiagramSession session, TextEditTarget target, string text, CommitReason reason)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(text);

        if (target.Part == TextEditPart.ConnectorLabel)
        {
            session.Editor.SetConnectorLabels(target.ElementId, text, null, null);
        }

        if (IsUml(target.Part))
        {
            return CommitUml(session.Editor, target, text, reason);
        }

        if (target.Part == TextEditPart.ShapeText)
        {
            session.Editor.Apply(document => Find(document, target) is GeometricShape shape && shape.Text != text
                ? DocumentEdits.ReplaceShape(document, shape with { Text = text })
                : document);
        }

        // A shape has one label: every reason closes the editor. Parts with several fields go on with Tab.
        _ = reason;

        return null;
    }

    // The rapid-entry chain: Enter opens a new row in the same compartment, Tab in the other one; an
    // empty new row, an emptied row or a lost focus ends it.
    private static TextEditTarget? CommitUml(DiagramEditor editor, TextEditTarget target, string text, CommitReason reason)
    {
        if (Find(editor.Document, target) is not UmlClassifierShape classifier)
        {
            return null;
        }

        string id = classifier.Id;
        string trimmed = text.Trim();
        TextEditTarget? Next(TextEditPart part) => reason == CommitReason.FocusLost ? null : new TextEditTarget(id, part, -1, IsNew: true);

        switch (target.Part)
        {
            case TextEditPart.UmlName:
                if (trimmed.Length > 0)
                {
                    editor.UpdateClassifier(id, shape => shape with { Name = trimmed });
                }

                return Next(classifier.Kind == UmlClassifierKind.Enumeration ? TextEditPart.UmlLiteral : TextEditPart.UmlAttribute);

            case TextEditPart.UmlLiteral:
                if (trimmed.Length == 0)
                {
                    if (!target.IsNew)
                    {
                        editor.UpdateClassifier(id, shape => Has(shape.Literals, target.Index) ? shape with { Literals = shape.Literals.RemoveAt(target.Index) } : shape);
                    }

                    return null;
                }

                editor.UpdateClassifier(id, shape => target.IsNew || !Has(shape.Literals, target.Index)
                    ? shape with { Literals = shape.Literals.Add(trimmed) }
                    : shape with { Literals = shape.Literals.SetItem(target.Index, trimmed) });

                return Next(TextEditPart.UmlLiteral);

            default:
                return CommitMember(editor, classifier, target, trimmed, reason);
        }
    }

    private static TextEditTarget? CommitMember(DiagramEditor editor, UmlClassifierShape classifier, TextEditTarget target, string trimmed, CommitReason reason)
    {
        string id = classifier.Id;
        bool fromOperations = target.Part == TextEditPart.UmlOperation;

        if (trimmed.Length == 0)
        {
            if (!target.IsNew)
            {
                editor.UpdateClassifier(id, shape => Remove(shape, fromOperations, target.Index));
            }

            return null;
        }

        UmlMember member = UmlMemberText.Parse(trimmed);
        bool toOperations = UmlMemberText.IsOperation(member.Signature);

        editor.UpdateClassifier(id, shape =>
        {
            ImmutableList<UmlMember> source = fromOperations ? shape.Operations : shape.Attributes;

            if (!target.IsNew && Has(source, target.Index) && fromOperations == toOperations)
            {
                return fromOperations
                    ? shape with { Operations = shape.Operations.SetItem(target.Index, member) }
                    : shape with { Attributes = shape.Attributes.SetItem(target.Index, member) };
            }

            UmlClassifierShape without = target.IsNew ? shape : Remove(shape, fromOperations, target.Index);

            return toOperations
                ? without with { Operations = without.Operations.Add(member) }
                : without with { Attributes = without.Attributes.Add(member) };
        });

        TextEditPart destination = toOperations ? TextEditPart.UmlOperation : TextEditPart.UmlAttribute;
        TextEditPart other = toOperations ? TextEditPart.UmlAttribute : TextEditPart.UmlOperation;

        return reason switch
        {
            CommitReason.Enter => new TextEditTarget(id, destination, -1, IsNew: true),
            CommitReason.Tab => new TextEditTarget(id, other, -1, IsNew: true),
            _ => null,
        };
    }

    private static UmlClassifierShape Remove(UmlClassifierShape shape, bool fromOperations, int index)
        => fromOperations
            ? Has(shape.Operations, index) ? shape with { Operations = shape.Operations.RemoveAt(index) } : shape
            : Has(shape.Attributes, index) ? shape with { Attributes = shape.Attributes.RemoveAt(index) } : shape;

    private static bool Has<T>(ImmutableList<T> list, int index) => index >= 0 && index < list.Count;

    // The row's box; a new row goes where it will appear, below the compartment's last row. A rotated
    // classifier is edited level, centred on the shape.
    private static Rect2D UmlBounds(UmlClassifierShape classifier, ITextMeasurer measurer, TextEditTarget target)
    {
        UmlLayout layout = UmlClassifierLayout.Compute(classifier, measurer);
        UmlPart part = target.Part switch
        {
            TextEditPart.UmlName => UmlPart.Name,
            TextEditPart.UmlAttribute => UmlPart.Attribute,
            TextEditPart.UmlOperation => UmlPart.Operation,
            _ => UmlPart.Literal,
        };
        Rect2D local;

        if (target.IsNew || (part != UmlPart.Name && layout.Rows.All(row => row.Part != part || row.Index != target.Index)))
        {
            Rect2D compartment = layout.Compartments.FirstOrDefault(candidate => candidate.Part == part).Bounds;
            int rows = layout.Rows.Count(row => row.Part == part);
            local = new Rect2D(0, compartment.Y + layout.CompartmentPaddingY + (rows * layout.LineHeight), compartment.Width, layout.LineHeight);
        }
        else
        {
            local = layout.Rows.First(row => row.Part == part && (part == UmlPart.Name || row.Index == target.Index)).Bounds;
        }

        if (classifier.Rotation == 0)
        {
            return new Rect2D(classifier.X + local.X, classifier.Y + local.Y, local.Width, local.Height);
        }

        Point2D centre = classifier.Center;

        return new Rect2D(centre.X - (local.Width / 2), centre.Y - (local.Height / 2), local.Width, local.Height);
    }

    private static Connector? FindConnector(DiagramDocument document, TextEditTarget target)
        => document.Connectors.FirstOrDefault(connector => connector.Id == target.ElementId);

    private static Shape? Find(DiagramDocument document, TextEditTarget target)
        => document.Shapes.FirstOrDefault(shape => shape.Id == target.ElementId);
}
