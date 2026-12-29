using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

public sealed class ShapeCatalogUmlTests
{
    [Fact]
    public void TheUmlCategory_HoldsTheFourClassifiersAndANote()
    {
        Assert.Equal(
            [("uml-class", "Class"), ("uml-abstract-class", "Abstract class"), ("uml-interface", "Interface"), ("uml-enumeration", "Enumeration"), ("uml-note", "Note")],
            ShapeCatalog.ByCategory(ShapeCategory.Uml).Select(template => (template.Key, template.DisplayName)));

        Assert.Equal((UmlClassifierKind.Class, false, "ClassName"), Of("uml-class"));
        Assert.Equal((UmlClassifierKind.Class, true, "AbstractClass"), Of("uml-abstract-class"));
        Assert.Equal((UmlClassifierKind.Interface, false, "InterfaceName"), Of("uml-interface"));
        Assert.Equal((UmlClassifierKind.Enumeration, false, "EnumName"), Of("uml-enumeration"));
        Assert.Equal(
            (ShapeKind.Note, 140.0, 80.0),
            ShapeCatalog.Find("uml-note")!.Prototype is GeometricShape note ? (note.Kind, note.Width, note.Height) : default);
    }

    [Fact]
    public void TheClassifierPrototypes_AreSizedToTheirContent()
        => Assert.All(
            ShapeCatalog.ByCategory(ShapeCategory.Uml).Select(template => template.Prototype).OfType<UmlClassifierShape>(),
            shape =>
            {
                Assert.Equal(160, shape.Width);
                Assert.Same(shape, UmlClassifierLayout.Normalize(shape, ApproximateTextMeasurer.Instance));
            });

    [Fact]
    public void AClassifierAdded_IsSizedWithTheEditorsMeasurer()
    {
        DiagramEditor editor = new(DiagramDocument.Empty, measurer: new WideMeasurer());

        Shape added = editor.AddFromTemplate(ShapeCatalog.Find("uml-interface")!, new Point2D(400, 300));

        UmlClassifierShape shape = Assert.IsType<UmlClassifierShape>(Assert.Single(editor.Document.Shapes));
        Assert.Equal(added.Id, shape.Id);
        Assert.Equal(UmlClassifierLayout.Compute(shape, new WideMeasurer()).MinSize.Width, shape.Width);
        Assert.True(shape.Width > 160);
    }

    // Twice as wide as the approximation: "InterfaceName" no longer fits in 160.
    private sealed class WideMeasurer : ITextMeasurer
    {
        public TextMetrics Measure(string text, TextStyle style) => new(text.Length * style.FontSize * 1.2, style.FontSize * 1.2, style.FontSize);
    }

    private static (UmlClassifierKind, bool, string) Of(string key)
        => ShapeCatalog.Find(key)!.Prototype is UmlClassifierShape shape ? (shape.Kind, shape.IsAbstract, shape.Name) : default;
}
