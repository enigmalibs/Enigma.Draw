using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

public sealed class UmlNormalizeTests
{
    private static readonly ITextMeasurer Measurer = ApproximateTextMeasurer.Instance;

    [Fact]
    public void Normalize_TakesTheContentsHeight_AndAtLeastItsWidth()
    {
        UmlClassifierShape small = UmlClassifierLayoutTests.Class(1, 1) with { Width = 40, Height = 300 };

        UmlClassifierShape normalized = UmlClassifierLayout.Normalize(small, Measurer);

        Assert.Equal((100, 88), (normalized.Width, normalized.Height));
        Assert.Equal(250, UmlClassifierLayout.Normalize(small with { Width = 250 }, Measurer).Width);
        Assert.Same(normalized, UmlClassifierLayout.Normalize(normalized, Measurer));
    }

    [Fact]
    public void TheDocumentNormalizer_ReplacesOnlyTheClassifiersThatNeedIt()
    {
        GeometricShape box = new() { Id = "box", Width = 5 };
        DiagramDocument document = DiagramDocument.Empty with { Shapes = [box, UmlClassifierLayoutTests.Class(0, 0)] };

        DiagramDocument normalized = UmlNormalizer.Normalize(document, Measurer);

        Assert.Same(box, normalized.Shapes[0]);
        Assert.Equal(56, normalized.Shapes[1].Height);
        Assert.Same(normalized, UmlNormalizer.Normalize(normalized, Measurer));
    }

    [Fact]
    public void OpeningADocument_SizesItsClassifiers_WithoutMakingItDirty()
    {
        DiagramEditor editor = new(DiagramDocument.Empty with { Shapes = [UmlClassifierLayoutTests.Class(2, 1) with { Height = 10 }] });

        Assert.Equal(32 + 48 + 28, editor.Document.Shapes[0].Height);
        Assert.False(editor.IsDirty);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void AnEdit_ResizesTheClassifier_InTheSameUndoStep()
    {
        DiagramEditor editor = new(DiagramDocument.Empty with { Shapes = [UmlClassifierLayoutTests.Class(0, 0)] });

        editor.Apply(document => DocumentEdits.ReplaceShape(document, ((UmlClassifierShape)document.Shapes[0]) with { Attributes = [new UmlMember { Signature = "x" }] }));

        Assert.Equal(32 + 28 + 12, editor.Document.Shapes[0].Height);
        editor.Undo();
        Assert.Equal(56, editor.Document.Shapes[0].Height);
    }

    [Fact]
    public void AClassifier_ResizesInWidthOnly_NeverNarrowerThanItsText()
    {
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with { Shapes = [UmlClassifierLayoutTests.Class(1, 1) with { X = 100, Y = 100, Width = 200 }] }),
            Measurer);
        session.Viewport.Size = new Size2D(800, 600);
        session.Editor.Select(["c"]);

        Assert.Equal(ResizeMode.HorizontalOnly, ShapeCapabilities.GetResizeMode(session.Editor.Document.Shapes[0]));

        // The right handle, at (300, 144), dragged far to the left: the left edge stays, at the minimum width.
        session.Interaction.OnPointerPressed(new PointerInput(new Point2D(300, 144), PointerButton.Left));
        session.Interaction.OnPointerMoved(new PointerInput(new Point2D(150, 144), PointerButton.None));
        session.Interaction.OnPointerMoved(new PointerInput(new Point2D(20, 144), PointerButton.None));
        session.Interaction.OnPointerReleased(new PointerInput(new Point2D(20, 144), PointerButton.Left));

        Assert.Equal(new Rect2D(100, 100, 100, 88), session.Editor.Document.Shapes[0].Bounds);
    }

    [Fact]
    public void ResizeMath_KeepsTheFixedEdge_AtTheMinimumSize()
        => Assert.Equal(
            new Rect2D(150, 0, 150, 60),
            ResizeMath.Resize(new GeometricShape { Id = "s", Width = 300 }, HandleKind.Left, new Point2D(280, 30), keepAspect: false, new Size2D(150, 0)));
}
