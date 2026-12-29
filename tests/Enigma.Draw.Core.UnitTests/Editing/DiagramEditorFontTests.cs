using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorFontTests
{
    private readonly DiagramEditor _editor = new(DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a" },
            new GeometricShape { Id = "b", FontSize = 20, FontFamily = "DejaVu Serif" },
            new GeometricShape { Id = "p", Pinned = true },
            new IconShape { Id = "i" },
            new GeometricShape { Id = "unselected" },
        ],
    });

    public DiagramEditorFontTests() => _editor.Select(["a", "b", "p", "i"]);

    private GeometricShape Shape(string id) => (GeometricShape)_editor.Document.Shapes.Single(shape => shape.Id == id);

    [Fact]
    public void TheSize_GoesToEverySelectedGeometricShape_PinnedIncluded_AsOneUndoStep()
    {
        Assert.True(_editor.SetFontSize(24.126));

        Assert.All(new[] { "a", "b", "p" }, id => Assert.Equal(24.13, Shape(id).FontSize));
        Assert.Equal(13, Shape("unselected").FontSize);

        _editor.Undo();
        Assert.Equal(13, Shape("a").FontSize);
        Assert.Equal(20, Shape("b").FontSize);
        Assert.False(_editor.CanUndo);
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(1000, 400)]
    public void TheSize_IsClamped(double size, double expected)
    {
        _editor.SetFontSize(size);

        Assert.Equal(expected, Shape("a").FontSize);
    }

    [Fact]
    public void ASizeThatIsNotFinite_IsRefused()
    {
        Assert.False(_editor.SetFontSize(double.NaN));
        Assert.False(_editor.SetFontSize(double.PositiveInfinity));
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void TheFamily_GoesToEverySelectedGeometricShape_TrimmedAndBlankMeaningTheDefault()
    {
        Assert.True(_editor.SetFontFamily("  Liberation Mono "));
        Assert.All(new[] { "a", "b", "p" }, id => Assert.Equal("Liberation Mono", Shape(id).FontFamily));

        Assert.True(_editor.SetFontFamily("  "));
        Assert.All(new[] { "a", "b", "p" }, id => Assert.Null(Shape(id).FontFamily));
        Assert.Null(Shape("unselected").FontFamily);
    }

    [Fact]
    public void NothingToChange_AddsNoStep()
    {
        _editor.Select(["i"]);

        Assert.False(_editor.SetFontSize(30));
        Assert.False(_editor.SetFontFamily("DejaVu Serif"));

        _editor.Select(["b"]);
        Assert.False(_editor.SetFontSize(20));
        Assert.False(_editor.SetFontFamily("DejaVu Serif"));
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void AClassifier_TakesTheFont_AndGrowsToFit_AsOneUndoStep()
    {
        DiagramEditor editor = new(
            DiagramDocument.Empty with { Shapes = [new UmlClassifierShape { Id = "c" }, new GeometricShape { Id = "g" }] },
            measurer: ApproximateTextMeasurer.Instance);
        editor.Select(["c", "g"]);
        UmlClassifierShape before = (UmlClassifierShape)editor.Document.Shapes[0];

        Assert.True(editor.SetFontSize(24));
        Assert.True(editor.SetFontFamily("DejaVu Serif"));

        UmlClassifierShape after = (UmlClassifierShape)editor.Document.Shapes[0];
        Assert.Equal((24d, "DejaVu Serif"), (after.FontSize, after.FontFamily));
        Assert.Equal(2 * before.Height, after.Height);
        Assert.Equal((24d, "DejaVu Serif"), (((GeometricShape)editor.Document.Shapes[1]).FontSize, ((GeometricShape)editor.Document.Shapes[1]).FontFamily));

        editor.Undo();
        editor.Undo();
        Assert.Equal(before, editor.Document.Shapes[0]);
        Assert.False(editor.CanUndo);
    }
}
