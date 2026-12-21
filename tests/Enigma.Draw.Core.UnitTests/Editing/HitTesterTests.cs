using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class HitTesterTests
{
    [Fact]
    public void ShapeAt_FindsTheTopmostShape()
    {
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "below", X = 0, Y = 0 }, new GeometricShape { Id = "above", X = 50, Y = 20 }],
        };

        Assert.Equal("above", HitTester.ShapeAt(document, new Point2D(60, 30))?.Id);
        Assert.Equal("below", HitTester.ShapeAt(document, new Point2D(10, 10))?.Id);
    }

    [Fact]
    public void ShapeAt_FollowsTheRotation()
    {
        // A 100 × 100 square turned 45° about (50, 50): its corners now point up, right, down, left.
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "diamond", X = 0, Y = 0, Width = 100, Height = 100, Rotation = 45 }],
        };

        Assert.Null(HitTester.ShapeAt(document, new Point2D(3, 3)));
        Assert.Equal("diamond", HitTester.ShapeAt(document, new Point2D(50, -15))?.Id);
    }

    [Fact]
    public void ShapeAt_MissesEmptySpace()
        => Assert.Null(HitTester.ShapeAt(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a" }] }, new Point2D(500, 500)));

    [Fact]
    public void ShapesIn_FindsEveryShapeTouchingTheArea_InZOrder()
    {
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "a", X = 0, Y = 0 },
                new GeometricShape { Id = "b", X = 300, Y = 0 },
                new GeometricShape { Id = "c", X = 100, Y = 100 },
            ],
        };

        Assert.Equal(["a", "c"], HitTester.ShapesIn(document, new Rect2D(50, 30, 100, 100)));
    }
}
