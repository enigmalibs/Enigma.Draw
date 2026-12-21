using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorPreviewTests
{
    private static DiagramEditor OneShape() => new(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a" }] });

    private static DiagramDocument MoveA(DiagramDocument document, double dx)
        => DocumentEdits.Move(document, new System.Collections.Generic.HashSet<string> { "a" }, dx, 0);

    [Fact]
    public void SeveralPreviewsThenCommit_AreOneUndoStep()
    {
        DiagramEditor editor = OneShape();

        editor.BeginPreview();
        editor.Preview(document => MoveA(document, 10));
        editor.Preview(document => MoveA(document, 20));
        editor.Preview(document => MoveA(document, 30));
        Assert.True(editor.IsPreviewing);
        Assert.Equal(30, editor.Document.Shapes[0].X);

        editor.CommitPreview();
        Assert.False(editor.IsPreviewing);
        Assert.Equal(30, editor.Document.Shapes[0].X);

        editor.Undo();
        Assert.Equal(0, editor.Document.Shapes[0].X);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void Cancel_RestoresTheStartingDocument()
    {
        DiagramEditor editor = OneShape();
        DiagramDocument start = editor.Document;

        editor.BeginPreview();
        editor.Preview(document => MoveA(document, 10));
        editor.CancelPreview();

        Assert.Same(start, editor.Document);
        Assert.False(editor.CanUndo);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void CommittingAnUnchangedPreview_AddsNothing()
    {
        DiagramEditor editor = OneShape();

        editor.BeginPreview();
        editor.Preview(document => MoveA(document, 10));
        editor.Preview(document => MoveA(document, 0));
        editor.CommitPreview();

        Assert.False(editor.CanUndo);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void UndoDuringAPreview_CancelsIt()
    {
        DiagramEditor editor = OneShape();
        editor.MoveSelection(0, 0);
        editor.Apply(document => MoveA(document, 5));

        editor.BeginPreview();
        editor.Preview(document => MoveA(document, 10));
        editor.Undo();

        Assert.False(editor.IsPreviewing);
        Assert.Equal(5, editor.Document.Shapes[0].X);
    }

    [Fact]
    public void ApplyDuringAPreview_CommitsItFirst()
    {
        DiagramEditor editor = OneShape();

        editor.BeginPreview();
        editor.Preview(document => MoveA(document, 10));
        editor.Apply(document => MoveA(document, 1));

        Assert.Equal(11, editor.Document.Shapes[0].X);
        editor.Undo();
        Assert.Equal(10, editor.Document.Shapes[0].X);
        editor.Undo();
        Assert.Equal(0, editor.Document.Shapes[0].X);
    }

    [Fact]
    public void PreviewWithoutBegin_Throws()
        => Assert.Throws<System.InvalidOperationException>(() => OneShape().Preview(document => document));
}
