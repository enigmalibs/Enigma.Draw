using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// Which text of a diagram an action edits: a double-click, <c>F2</c>, or adding a row to a classifier.
/// </summary>
internal static class TextEditTargets
{
    /// <summary>
    /// The text a double-click on an element edits.
    /// </summary>
    /// <param name="id">The element's id.</param>
    /// <param name="shape">The shape with that id, or <see langword="null"/> for a connector.</param>
    /// <param name="world">Where the click landed, in world units.</param>
    /// <param name="measurer">Measures the rows of a classifier.</param>
    /// <returns>The text, or <see langword="null"/> when the element has none.</returns>
    public static TextEditTarget? At(string id, Shape? shape, Point2D world, ITextMeasurer measurer) => shape switch
    {
        null => new TextEditTarget(id, TextEditPart.ConnectorLabel),
        GeometricShape => new TextEditTarget(id, TextEditPart.ShapeText),
        UmlClassifierShape classifier => At(classifier, world, measurer),
        _ => null,
    };

    /// <summary>
    /// The text <c>F2</c> edits: that of the only element selected.
    /// </summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The text, or <see langword="null"/> when there is none.</returns>
    public static TextEditTarget? ForSelection(DiagramEditor editor)
    {
        if (editor.Selection.Count != 1)
        {
            return null;
        }

        return editor.SelectedShapes switch
        {
            [GeometricShape shape] => new TextEditTarget(shape.Id, TextEditPart.ShapeText),
            [UmlClassifierShape classifier] => new TextEditTarget(classifier.Id, TextEditPart.UmlName),
            _ => editor.SelectedConnectors is [{ } connector] ? new TextEditTarget(connector.Id, TextEditPart.ConnectorLabel) : null,
        };
    }

    /// <summary>
    /// A new row of the selected classifier.
    /// </summary>
    /// <param name="editor">The editor.</param>
    /// <param name="part">The kind of row.</param>
    /// <returns>The row, or <see langword="null"/> unless one classifier with that compartment is selected.</returns>
    public static TextEditTarget? NewRow(DiagramEditor editor, TextEditPart part)
        => editor is { Selection.Count: 1, SelectedShapes: [UmlClassifierShape classifier] }
            && (part == TextEditPart.UmlLiteral) == (classifier.Kind == UmlClassifierKind.Enumeration)
            && part is TextEditPart.UmlAttribute or TextEditPart.UmlOperation or TextEditPart.UmlLiteral
                ? new TextEditTarget(classifier.Id, part, -1, IsNew: true)
                : null;

    // What is under the click: a row, a new row in an empty part of a compartment, else the name.
    private static TextEditTarget At(UmlClassifierShape classifier, Point2D world, ITextMeasurer measurer)
    {
        UmlLayout layout = UmlClassifierLayout.Compute(classifier, measurer);

        return UmlClassifierLayout.HitTest(layout, ShapeBounds.WorldToLocal(classifier, world)) switch
        {
            (UmlPart.Attribute, int index) => new TextEditTarget(classifier.Id, TextEditPart.UmlAttribute, index, IsNew: index < 0),
            (UmlPart.Operation, int index) => new TextEditTarget(classifier.Id, TextEditPart.UmlOperation, index, IsNew: index < 0),
            (UmlPart.Literal, int index) => new TextEditTarget(classifier.Id, TextEditPart.UmlLiteral, index, IsNew: index < 0),
            _ => new TextEditTarget(classifier.Id, TextEditPart.UmlName),
        };
    }
}
