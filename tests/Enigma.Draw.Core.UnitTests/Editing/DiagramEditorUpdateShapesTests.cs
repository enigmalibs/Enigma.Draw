using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorUpdateShapesTests
{
    private readonly DiagramEditor _editor = new(DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", X = 0, Width = 120 },
            new GeometricShape { Id = "b", X = 200, Width = 40 },
            new GeometricShape { Id = "p", X = 400, Pinned = true },
        ],
    });

    private Shape Shape(string id) => _editor.Document.Shapes.Single(shape => shape.Id == id);

    [Fact]
    public void SeveralShapes_ChangeAsOneUndoStep_RoundedAndNormalized()
    {
        Assert.True(_editor.UpdateShapes(["a", "b"], shape => shape with { Rotation = -45.004 }));

        Assert.Equal(315, Shape("a").Rotation);
        Assert.Equal(315, Shape("b").Rotation);

        _editor.Undo();
        Assert.Equal(0, Shape("a").Rotation);
        Assert.Equal(0, Shape("b").Rotation);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void APinnedShape_IsSkipped()
    {
        _editor.UpdateShapes(["a", "p"], shape => shape with { Y = 50 });

        Assert.Equal(50, Shape("a").Y);
        Assert.Equal(0, Shape("p").Y);
    }

    [Fact]
    public void AnInvalidResultForOneShape_LeavesItAlone_WhileTheOthersChange()
    {
        // 50 less wide: a becomes 70, b would be -10.
        _editor.UpdateShapes(["a", "b"], shape => shape with { Width = shape.Width - 50 });

        Assert.Equal(70, Shape("a").Width);
        Assert.Equal(40, Shape("b").Width);
    }

    [Fact]
    public void NothingValid_ChangesNothing_AndAddsNoStep()
    {
        Assert.False(_editor.UpdateShapes(["a", "b", "p", "missing"], shape => shape with { Width = double.NaN }));
        Assert.False(_editor.UpdateShapes(["a"], shape => shape));
        Assert.False(_editor.UpdateShapes([], shape => shape with { X = 1 }));

        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void UpdateShape_StillChangesOneShape()
    {
        Assert.True(_editor.UpdateShape("b", shape => shape with { X = 210.126 }));

        Assert.Equal(210.13, Shape("b").X);
        Assert.Equal(0, Shape("a").X);
    }

    [Theory]
    [InlineData(5_000_000, 100, 1_000_000, 100)]
    [InlineData(-5_000_000, 100, -1_000_000, 100)]
    [InlineData(0, 5_000_000, 0, 100_000)]
    public void AValueBeyondTheLimitsOfTheFile_IsClamped_AndReadBackAsItWasSaved(double place, double size, double expectedPlace, double expectedSize)
    {
        _editor.UpdateShape("a", shape => shape with { X = place, Y = place, Width = size, Height = size });

        Shape changed = Shape("a");
        Assert.Equal((expectedPlace, expectedPlace), (changed.X, changed.Y));
        Assert.Equal((expectedSize, expectedSize), (changed.Width, changed.Height));
        Assert.Equal(changed, DiagramSerializer.Deserialize(DiagramSerializer.Serialize(_editor.Document)).Shapes[0]);
    }
}
