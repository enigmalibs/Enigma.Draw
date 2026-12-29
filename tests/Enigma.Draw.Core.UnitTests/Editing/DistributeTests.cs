using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DistributeTests
{
    private static DiagramDocument Row(DistributeAxis axis, params (double Position, double Size, bool Pinned)[] shapes) => DiagramDocument.Empty with
    {
        Shapes = [.. shapes.Select((shape, i) => new GeometricShape
        {
            Id = $"s{i}",
            X = axis == DistributeAxis.Horizontal ? shape.Position : 0,
            Y = axis == DistributeAxis.Vertical ? shape.Position : 0,
            Width = axis == DistributeAxis.Horizontal ? shape.Size : 40,
            Height = axis == DistributeAxis.Vertical ? shape.Size : 40,
            Pinned = shape.Pinned,
        })],
    };

    private static double[] Distributed(DistributeAxis axis, DiagramDocument document)
    {
        DiagramDocument result = ArrangeOperations.Distribute(document, document.Shapes.Select(shape => shape.Id).ToHashSet(), axis);

        return [.. result.Shapes.Select(shape => axis == DistributeAxis.Horizontal ? shape.X : shape.Y)];
    }

    [Theory]
    [InlineData(DistributeAxis.Horizontal)]
    [InlineData(DistributeAxis.Vertical)]
    public void ThreeShapes_GetEqualGaps(DistributeAxis axis)
        => Assert.Equal([0, 200, 400], Distributed(axis, Row(axis, (0, 100, false), (150, 100, false), (400, 100, false))));

    [Theory]
    [InlineData(DistributeAxis.Horizontal)]
    [InlineData(DistributeAxis.Vertical)]
    public void FiveShapes_GetEqualGaps(DistributeAxis axis)
        => Assert.Equal(
            [0, 100, 200, 300, 400],
            Distributed(axis, Row(axis, (0, 50, false), (60, 50, false), (70, 50, false), (300, 50, false), (400, 50, false))));

    [Fact]
    public void UnequalSizes_GetEqualGapsBetweenEdges()
        => Assert.Equal(
            [0, 180, 300, 500],
            Distributed(DistributeAxis.Horizontal, Row(DistributeAxis.Horizontal, (0, 100, false), (120, 40, false), (200, 120, false), (500, 100, false))));

    [Fact]
    public void APinnedShapeInTheMiddle_SplitsTheRuns()
        => Assert.Equal(
            [0, 100, 200, 400, 600],
            Distributed(DistributeAxis.Horizontal, Row(DistributeAxis.Horizontal, (0, 50, false), (10, 50, false), (200, 50, true), (300, 50, false), (600, 50, false))));

    [Fact]
    public void TheOrder_IsByCentre_NotByDrawingOrder()
        => Assert.Equal(
            [400, 0, 200],
            Distributed(DistributeAxis.Horizontal, Row(DistributeAxis.Horizontal, (400, 100, false), (0, 100, false), (150, 100, false))));

    [Fact]
    public void ARunThatDoesNotFit_OverlapsEvenly()
        => Assert.Equal(
            [0, 50, 100],
            Distributed(DistributeAxis.Horizontal, Row(DistributeAxis.Horizontal, (0, 100, false), (30, 100, false), (100, 100, false))));

    [Fact]
    public void FewerThanThree_ChangesNothing()
    {
        DiagramDocument document = Row(DistributeAxis.Horizontal, (0, 100, false), (500, 100, false));

        Assert.Same(document, ArrangeOperations.Distribute(document, new HashSet<string> { "s0", "s1" }, DistributeAxis.Horizontal));
    }

    [Fact]
    public void TheEditor_DistributesAsOneStep()
    {
        DiagramEditor editor = new(Row(DistributeAxis.Horizontal, (0, 100, false), (150, 100, false), (400, 100, false)));
        editor.SelectAll();

        Assert.True(editor.Distribute(DistributeAxis.Horizontal));
        Assert.Equal(200, editor.Document.Shapes[1].X);
        editor.Undo();
        Assert.Equal(150, editor.Document.Shapes[1].X);
        Assert.False(editor.CanUndo);
    }
}
