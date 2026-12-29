using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorRotationTests
{
    private static DiagramEditor Editor() => new(DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", Rotation = 30 },
            new GeometricShape { Id = "b", Rotation = 300 },
            new GeometricShape { Id = "p", Rotation = 10, Pinned = true },
        ],
    });

    [Fact]
    public void RotateSelection_TurnsEachUnpinnedShape_AsOneStep()
    {
        DiagramEditor editor = Editor();
        editor.SelectAll();

        Assert.True(editor.RotateSelection(90));

        Assert.Equal(120, editor.Document.Shapes[0].Rotation);
        Assert.Equal(30, editor.Document.Shapes[1].Rotation);
        Assert.Equal(10, editor.Document.Shapes[2].Rotation);

        editor.Undo();
        Assert.Equal(30, editor.Document.Shapes[0].Rotation);
    }

    [Fact]
    public void CounterClockwise_WrapsBelowZero()
    {
        DiagramEditor editor = Editor();
        editor.Select(["a"]);

        editor.RotateSelection(-90);

        Assert.Equal(300, editor.Document.Shapes[0].Rotation);
    }

    [Fact]
    public void ResetRotation_ReturnsToZero_AndIsANoOpWhenAlreadyThere()
    {
        DiagramEditor editor = Editor();
        editor.Select(["a", "b"]);

        Assert.True(editor.ResetRotation());
        Assert.Equal(0, editor.Document.Shapes[0].Rotation);
        Assert.Equal(0, editor.Document.Shapes[1].Rotation);

        Assert.False(editor.ResetRotation());
    }
}
