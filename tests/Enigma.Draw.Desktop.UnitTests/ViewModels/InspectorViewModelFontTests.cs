using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

/// <summary>
/// The font fields: shown for geometric shapes and classifiers, a shared value or none, and a value
/// set goes to all.
/// </summary>
public sealed class InspectorViewModelFontTests
{
    private readonly ActiveSession _active = new();
    private readonly FakeFontCatalog _fonts = new("DejaVu Sans", "DejaVu Serif");
    private readonly InspectorViewModel _inspector;
    private readonly DiagramEditor _editor;

    public InspectorViewModelFontTests()
    {
        _inspector = new InspectorViewModel(_active, new ArrangeCommandsViewModel(_active), new FakeIconPicker(), _fonts);
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with
            {
                Shapes =
                [
                    new GeometricShape { Id = "a", Text = "A" },
                    new GeometricShape { Id = "b", Kind = ShapeKind.Text, Text = "B" },
                    new GeometricShape { Id = "c", FontSize = 20, FontFamily = "DejaVu Serif", Pinned = true },
                    new IconShape { Id = "i" },
                    new UmlClassifierShape { Id = "u" },
                ],
            }),
            ApproximateTextMeasurer.Instance);
        _active.Current = session;
        _editor = session.Editor;
    }

    private GeometricShape Shape(string id) => (GeometricShape)_editor.Document.Shapes.Single(shape => shape.Id == id);

    [Fact]
    public void TheFamilies_AreTheDefaultThenTheCatalog_ReadOnlyWhenAskedFor()
    {
        Assert.Equal(0, _fonts.Reads);

        Assert.Equal(["Default (Inter)", "DejaVu Sans", "DejaVu Serif"], _inspector.FontFamilies.Select(choice => choice.DisplayName));
        Assert.Null(_inspector.FontFamilies[0].Name);
        _ = _inspector.FontFamilies;
        Assert.Equal(1, _fonts.Reads);
    }

    [Fact]
    public void SharedValues_Show_AndDifferentOnesAreEmpty()
    {
        _editor.Select(["a", "b"]);

        Assert.True(_inspector.ShowFont);
        Assert.False(_inspector.ShowText);
        Assert.Equal(13, _inspector.FontSize);
        Assert.Equal(FontFamilyChoice.Default, _inspector.FontFamily);

        _editor.Select(["a", "c"]);

        Assert.Null(_inspector.FontSize);
        Assert.Null(_inspector.FontFamily);

        _editor.Select(["c"]);

        Assert.True(_inspector.ShowText);
        Assert.Equal(20, _inspector.FontSize);
        Assert.Equal(_inspector.FontFamilies[2], _inspector.FontFamily);
    }

    [Fact]
    public void ASizeAndAFamily_GoToEveryShape_PinnedIncluded_EachAsOneUndoStep()
    {
        _editor.Select(["a", "b", "c"]);

        _inspector.FontSize = 32;
        _inspector.FontFamily = _inspector.FontFamilies[1];

        Assert.All(new[] { "a", "b", "c" }, id => Assert.Equal(32, Shape(id).FontSize));
        Assert.All(new[] { "a", "b", "c" }, id => Assert.Equal("DejaVu Sans", Shape(id).FontFamily));
        Assert.Equal(32, _inspector.FontSize);
        Assert.Equal(_inspector.FontFamilies[1], _inspector.FontFamily);

        _editor.Undo();
        Assert.Equal("DejaVu Serif", Shape("c").FontFamily);
        Assert.Equal(32, Shape("c").FontSize);
        _editor.Undo();
        Assert.Equal(20, Shape("c").FontSize);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void TheDefaultChoice_ReturnsAShapeToTheDefaultFont()
    {
        _editor.Select(["c"]);

        _inspector.FontFamily = FontFamilyChoice.Default;

        Assert.Null(Shape("c").FontFamily);
        Assert.Equal(FontFamilyChoice.Default, _inspector.FontFamily);
    }

    [Fact]
    public void AnEmptyField_ChangesNothing()
    {
        _editor.Select(["a", "c"]);

        _inspector.FontSize = null;
        _inspector.FontFamily = null;

        Assert.Equal(13, Shape("a").FontSize);
        Assert.Equal(20, Shape("c").FontSize);
        Assert.Null(Shape("a").FontFamily);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void AnIcon_InTheSelection_HidesTheFontFields()
    {
        _editor.Select(["a", "i"]);

        Assert.False(_inspector.ShowFont);
        Assert.Null(_inspector.FontSize);

        _inspector.FontSize = 40;
        Assert.Equal(13, Shape("a").FontSize);
    }

    [Fact]
    public void AClassifier_ShowsTheFontFields_AndTakesTheFont()
    {
        _editor.Select(["u"]);

        Assert.True(_inspector.ShowFont);
        Assert.False(_inspector.ShowText);
        Assert.Equal(UmlClassifierShape.DefaultFontSize, _inspector.FontSize);
        Assert.Equal(FontFamilyChoice.Default, _inspector.FontFamily);

        _inspector.FontSize = 18;
        _inspector.FontFamily = _inspector.FontFamilies[2];

        UmlClassifierShape classifier = (UmlClassifierShape)_editor.Document.Shapes.Single(shape => shape.Id == "u");
        Assert.Equal((18d, "DejaVu Serif"), (classifier.FontSize, classifier.FontFamily));
    }

    [Fact]
    public void AClassifierWithAGeometricShape_ShowsTheirCommonValues()
    {
        _editor.Select(["a", "u"]);

        Assert.True(_inspector.ShowFont);
        Assert.Null(_inspector.FontSize);
        Assert.Equal(FontFamilyChoice.Default, _inspector.FontFamily);

        _inspector.FontSize = 16;

        Assert.Equal(16, Shape("a").FontSize);
        Assert.Equal(16, ((UmlClassifierShape)_editor.Document.Shapes.Single(shape => shape.Id == "u")).FontSize);
        Assert.Equal(16, _inspector.FontSize);
    }

    [Fact]
    public void ARefusedSize_SnapsBackToTheClampedValue()
    {
        _editor.Select(["a"]);

        _inspector.FontSize = 1;

        Assert.Equal(4, Shape("a").FontSize);
        Assert.Equal(4, _inspector.FontSize);
    }
}
