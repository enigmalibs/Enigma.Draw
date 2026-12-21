using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorSelectionTests
{
    private static DiagramEditor ThreeShapes() => new(DiagramDocument.Empty with
    {
        Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b" }, new GeometricShape { Id = "c" }],
        Connectors = [new Connector { Id = "ab", Source = ConnectorEnd.Attached("a", AnchorSide.Right), Target = ConnectorEnd.Attached("b", AnchorSide.Left) }],
    });

    [Fact]
    public void SelectToggleClearAndAll()
    {
        DiagramEditor editor = ThreeShapes();

        editor.Select(["a", "unknown"]);
        Assert.Equal(["a"], editor.Selection);

        editor.ToggleSelection("b");
        Assert.Equal(["a", "b"], editor.SelectedShapes.Select(shape => shape.Id));

        editor.ToggleSelection("a");
        Assert.Equal(["b"], editor.Selection);

        editor.SelectAll();
        Assert.Equal(4, editor.Selection.Count);

        editor.ClearSelection();
        Assert.Empty(editor.Selection);
    }

    [Fact]
    public void SelectionChanges_AddNoHistory_ButRaiseChanged()
    {
        DiagramEditor editor = ThreeShapes();
        int changes = 0;
        editor.Changed += (_, _) => changes++;

        editor.Select(["a"]);
        editor.Select(["a"]);
        editor.ClearSelection();

        Assert.False(editor.CanUndo);
        Assert.False(editor.IsDirty);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void TheSelection_IsPrunedAfterUndo()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);
        editor.AddShape(new GeometricShape { Id = "new" });
        Assert.Equal(["new"], editor.Selection);

        editor.Undo();

        Assert.Empty(editor.Selection);
    }

    [Fact]
    public void DeleteSelection_IsOneStep_AndUndoBringsItBack()
    {
        DiagramEditor editor = ThreeShapes();
        editor.Select(["a", "c"]);

        Assert.True(editor.DeleteSelection());
        Assert.Equal(["b"], editor.Document.Shapes.Select(shape => shape.Id));
        Assert.Empty(editor.Document.Connectors);
        Assert.Empty(editor.Selection);
        Assert.True(editor.IsDirty);

        editor.Undo();
        Assert.Equal(3, editor.Document.Shapes.Count);
        Assert.Single(editor.Document.Connectors);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void MoveSelection_MovesOnlyTheSelection()
    {
        DiagramEditor editor = ThreeShapes();
        editor.Select(["b"]);

        editor.MoveSelection(10, 5);

        Assert.Equal(10, editor.Document.Shapes[1].X);
        Assert.Equal(0, editor.Document.Shapes[0].X);
    }

    [Fact]
    public void DeleteWithNothingSelected_ChangesNothing()
    {
        DiagramEditor editor = ThreeShapes();

        Assert.False(editor.DeleteSelection());
        Assert.False(editor.CanUndo);
    }
}
