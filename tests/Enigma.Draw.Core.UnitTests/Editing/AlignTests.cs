using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class AlignTests
{
    private static readonly HashSet<string> All = ["a", "b", "c"];

    private static DiagramDocument Document(params string[] pinned) => DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", X = 0, Y = 0, Width = 100, Height = 50, Pinned = pinned.Contains("a") },
            new GeometricShape { Id = "b", X = 200, Y = 100, Width = 50, Height = 100, Pinned = pinned.Contains("b") },
            new GeometricShape { Id = "c", X = 50, Y = 300, Width = 80, Height = 40, Pinned = pinned.Contains("c") },
        ],
    };

    private static (double X, double Y)[] Positions(DiagramDocument document) => [.. document.Shapes.Select(shape => (shape.X, shape.Y))];

    // The selection's box is (0, 0)–(250, 340).
    [Theory]
    [InlineData(Alignment.Left, 0, 0, 0, 100, 0, 300)]
    [InlineData(Alignment.HorizontalCenter, 75, 0, 100, 100, 85, 300)]
    [InlineData(Alignment.Right, 150, 0, 200, 100, 170, 300)]
    [InlineData(Alignment.Top, 0, 0, 200, 0, 50, 0)]
    [InlineData(Alignment.VerticalCenter, 0, 145, 200, 120, 50, 150)]
    [InlineData(Alignment.Bottom, 0, 290, 200, 240, 50, 300)]
    public void EachMode_UsesTheSelectionsBox(Alignment alignment, double ax, double ay, double bx, double by, double cx, double cy)
        => Assert.Equal([(ax, ay), (bx, by), (cx, cy)], Positions(ArrangeOperations.Align(Document(), All, alignment)));

    [Fact]
    public void WithAPinnedShape_TheOthersMeetIt_AndItStays()
        => Assert.Equal([(200, 0), (200, 100), (200, 300)], Positions(ArrangeOperations.Align(Document("b"), All, Alignment.Left)));

    [Fact]
    public void WithTwoPinnedShapes_TheReferenceIsTheirBox()
        => Assert.Equal([(0, 0), (200, 100), (170, 300)], Positions(ArrangeOperations.Align(Document("a", "b"), All, Alignment.Right)));

    [Fact]
    public void ARotatedShape_AlignsByItsBoundingBox()
    {
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "r", X = 100, Y = 0, Width = 100, Height = 100, Rotation = 45 },
                new GeometricShape { Id = "d", X = 0, Y = 200, Width = 100, Height = 100 },
            ],
        };

        DiagramDocument aligned = ArrangeOperations.Align(document, new HashSet<string> { "r", "d" }, Alignment.Left);

        Assert.Equal(20.71, aligned.Shapes[0].X);
        Assert.Equal(0, ShapeBounds.WorldAabb(aligned.Shapes[0]).Left, 0.01);
        Assert.Equal(0, aligned.Shapes[1].X);
    }

    [Fact]
    public void OneShape_OrOnlyPinnedShapes_ChangeNothing()
    {
        DiagramDocument document = Document("a", "b", "c");

        Assert.Same(document, ArrangeOperations.Align(document, new HashSet<string> { "a" }, Alignment.Right));
        Assert.Same(document, ArrangeOperations.Align(document, All, Alignment.Right));
    }

    [Fact]
    public void AlreadyAligned_ChangesNothing()
    {
        DiagramDocument document = ArrangeOperations.Align(Document(), All, Alignment.Top);

        Assert.Same(document, ArrangeOperations.Align(document, All, Alignment.Top));
    }

    [Fact]
    public void TheEditor_AlignsAsOneStep()
    {
        DiagramEditor editor = new(Document());
        editor.SelectAll();

        Assert.True(editor.Align(Alignment.Left));
        editor.Undo();

        Assert.Equal(Positions(Document()), Positions(editor.Document));
        Assert.False(editor.CanUndo);
    }
}
