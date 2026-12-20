using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorTests
{
    private static DiagramDocument AddBox(DiagramDocument document, string id)
        => document with { Shapes = document.Shapes.Add(new GeometricShape { Id = id }) };

    [Fact]
    public void Apply_ChangesTheDocument_AndUndoRedoWalkTheHistory()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);

        editor.Apply(document => AddBox(document, "a"));
        editor.Apply(document => AddBox(document, "b"));

        Assert.Equal(2, editor.Document.Shapes.Count);
        editor.Undo();
        Assert.Single(editor.Document.Shapes);
        editor.Undo();
        Assert.Empty(editor.Document.Shapes);
        Assert.False(editor.CanUndo);
        editor.Redo();
        Assert.Single(editor.Document.Shapes);
        Assert.True(editor.CanRedo);
    }

    [Fact]
    public void UndoBackToTheSavedDocument_IsNotDirty()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);

        editor.Apply(document => AddBox(document, "a"));
        Assert.True(editor.IsDirty);

        editor.Undo();
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void MarkSaved_MakesTheCurrentDocumentClean_AndUndoMakesItDirtyAgain()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);
        editor.Apply(document => AddBox(document, "a"));

        editor.MarkSaved();
        Assert.False(editor.IsDirty);

        editor.Undo();
        Assert.True(editor.IsDirty);
    }

    [Fact]
    public void ANoOpEdit_AddsNoHistory_AndRaisesNothing()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);
        int changes = 0;
        editor.Changed += (_, _) => changes++;

        Assert.False(editor.Apply(document => document));

        Assert.False(editor.CanUndo);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Changed_IsRaisedForEditsUndoRedoAndSaves()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);
        int changes = 0;
        editor.Changed += (_, _) => changes++;

        editor.Apply(document => AddBox(document, "a"));
        editor.Undo();
        editor.Redo();
        editor.MarkSaved();

        Assert.Equal(4, changes);
    }

    [Fact]
    public void TheHistory_KeepsAtMost200Steps()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);

        for (int i = 0; i < 205; i++)
        {
            editor.Apply(document => AddBox(document, $"s{i}"));
        }

        int undone = 0;
        while (editor.CanUndo)
        {
            editor.Undo();
            undone++;
        }

        Assert.Equal(200, undone);
        Assert.Equal(5, editor.Document.Shapes.Count);
    }

    [Fact]
    public void NewId_UsesTheFactory()
    {
        int next = 0;
        DiagramEditor editor = new(DiagramDocument.Empty, () => $"id{++next}");

        Assert.Equal("id1", editor.NewId());
        Assert.Equal("id2", editor.NewId());
    }

    [Fact]
    public void TheDefaultIds_AreTwelveLowercaseHexCharacters()
        => Assert.Matches("^[0-9a-f]{12}$", new DiagramEditor(DiagramDocument.Empty).NewId());
}
