using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class ShapeIndexTests
{
    private static readonly DiagramDocument Document = DiagramDocument.Empty with
    {
        Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b" }, new GeometricShape { Id = "a", X = 9 }],
    };

    [Fact]
    public void Find_GivesTheFirstShapeWithTheId()
    {
        Assert.Same(Document.Shapes[0], ShapeIndex.Find(Document, "a"));
        Assert.Same(Document.Shapes[1], ShapeIndex.Find(Document, "b"));
        Assert.Null(ShapeIndex.Find(Document, "B"));
    }

    [Fact]
    public void AnEditedDocument_IsLookedUpAnew()
    {
        Assert.NotNull(ShapeIndex.Find(Document, "b"));

        DiagramDocument edited = Document with { Shapes = Document.Shapes.RemoveAt(1).Add(new GeometricShape { Id = "c" }) };

        Assert.Null(ShapeIndex.Find(edited, "b"));
        Assert.Same(edited.Shapes[2], ShapeIndex.Find(edited, "c"));
        Assert.NotNull(ShapeIndex.Find(Document, "b"));
    }
}
