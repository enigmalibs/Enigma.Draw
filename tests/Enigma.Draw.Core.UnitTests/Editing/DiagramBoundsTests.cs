using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramBoundsTests
{
    [Fact]
    public void AnEmptyDiagram_HasNoBounds() => Assert.Null(DiagramBounds.Of(DiagramDocument.Empty));

    [Fact]
    public void TheBounds_AreTheUnionOfTheRotatedShapes()
    {
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "a", X = 0, Y = 0, Width = 100, Height = 50 },
                new GeometricShape { Id = "b", X = 200, Y = 200, Width = 120, Height = 60, Rotation = 90 },
            ],
        };

        // b turned 90° about (260, 230) spans (230, 170)–(290, 290).
        Assert.Equal(new Rect2D(0, 0, 290, 290), DiagramBounds.Of(document));
    }
}
