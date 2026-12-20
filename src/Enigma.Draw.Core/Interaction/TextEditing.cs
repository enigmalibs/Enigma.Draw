using System;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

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

        return target.Part == TextEditPart.ConnectorLabel
            ? FindConnector(document, target)?.Label ?? string.Empty
            : Find(document, target) is GeometricShape shape ? shape.Text : string.Empty;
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

        return Find(session.Editor.Document, target) is { } shape ? ShapeBounds.WorldAabb(shape) : default;
    }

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

    private static Connector? FindConnector(DiagramDocument document, TextEditTarget target)
        => document.Connectors.FirstOrDefault(connector => connector.Id == target.ElementId);

    private static Shape? Find(DiagramDocument document, TextEditTarget target)
        => document.Shapes.FirstOrDefault(shape => shape.Id == target.ElementId);
}
