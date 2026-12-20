using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class ZOrderTests
{
    private static readonly DiagramDocument Document = DiagramDocument.Empty with
    {
        Shapes = [.. new[] { "a", "b", "c", "d" }.Select(id => new GeometricShape { Id = id })],
    };

    private static readonly HashSet<string> BAndD = ["b", "d"];

    private static string[] Order(DiagramDocument document) => [.. document.Shapes.Select(shape => shape.Id)];

    [Fact]
    public void BringToFront_MovesTheSelectionToTheEnd_InOrder()
        => Assert.Equal(["a", "c", "b", "d"], Order(ArrangeOperations.BringToFront(Document, BAndD)));

    [Fact]
    public void SendToBack_MovesTheSelectionToTheStart_InOrder()
        => Assert.Equal(["b", "d", "a", "c"], Order(ArrangeOperations.SendToBack(Document, BAndD)));

    [Fact]
    public void AlreadyInFront_ChangesNothing()
        => Assert.Same(Document, ArrangeOperations.BringToFront(Document, new HashSet<string> { "d" }));

    [Fact]
    public void TheShapeInFront_IsTheOneClicked()
    {
        DiagramEditor editor = new(Document);
        Assert.Equal("d", HitTester.ShapeAt(editor.Document, new Point2D(10, 10))?.Id);

        editor.Select(["a"]);
        Assert.True(editor.BringToFront());
        Assert.Equal("a", HitTester.ShapeAt(editor.Document, new Point2D(10, 10))?.Id);

        Assert.True(editor.SendToBack());
        Assert.Equal("d", HitTester.ShapeAt(editor.Document, new Point2D(10, 10))?.Id);

        editor.Undo();
        Assert.Equal(["b", "c", "d", "a"], Order(editor.Document));
    }
}
