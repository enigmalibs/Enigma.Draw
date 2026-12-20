using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorClipboardTests
{
    private readonly DiagramEditor _editor = new(DiagramFragmentTests.Document);

    [Fact]
    public void Copy_WithNothingSelected_IsNull()
        => Assert.Null(_editor.CopySelection());

    [Fact]
    public void Cut_CopiesThenDeletes_AsOneUndoStep()
    {
        _editor.Select(["a"]);

        string? text = _editor.CutSelection();

        Assert.NotNull(text);
        Assert.DoesNotContain(_editor.Document.Shapes, shape => shape.Id == "a");
        Assert.DoesNotContain(_editor.Document.Connectors, connector => connector.Id == "ab");
        _editor.Undo();
        Assert.Same(DiagramFragmentTests.Document, _editor.Document);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void RepeatedPastes_StepFurtherEachTime_AndSelectWhatTheyAdd()
    {
        _editor.Select(["a"]);
        string text = _editor.CopySelection()!;

        Assert.True(_editor.Paste(text));
        Shape first = _editor.Document.Shapes[^1];
        Assert.Equal([first.Id], _editor.SelectedShapes.Select(shape => shape.Id));

        Assert.True(_editor.Paste(text));
        Shape second = _editor.Document.Shapes[^1];

        Assert.Equal(new Point2D(20, 20), new Point2D(first.X, first.Y));
        Assert.Equal(new Point2D(40, 40), new Point2D(second.X, second.Y));
        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void PastingAtAPoint_CentresTheFragmentOnIt()
    {
        _editor.Select(["a", "b"]);
        string text = _editor.CopySelection()!;

        Assert.True(_editor.Paste(text, new Point2D(1000, 1000)));

        Rect2D pasted = DiagramBounds.Of(DiagramDocument.Empty with { Shapes = [.. _editor.SelectedShapes] })!.Value;
        Assert.Equal(new Point2D(1000, 1000), pasted.Center);
    }

    [Fact]
    public void PastingSomethingElse_ChangesNothing()
    {
        Assert.False(_editor.Paste("not a diagram"));
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void Duplicate_SelectsTheCopies_AsOneStep()
    {
        _editor.Select(["a", "b"]);

        Assert.True(_editor.DuplicateSelection());

        Assert.Equal(5, _editor.Document.Shapes.Count);
        Assert.Equal(4, _editor.Document.Connectors.Count);
        Assert.Equal(3, _editor.Selection.Count);
        Assert.DoesNotContain("a", _editor.Selection);
        Assert.All(_editor.SelectedShapes, shape => Assert.Equal(20, shape.Y));
        _editor.Undo();
        Assert.Same(DiagramFragmentTests.Document, _editor.Document);
    }
}
