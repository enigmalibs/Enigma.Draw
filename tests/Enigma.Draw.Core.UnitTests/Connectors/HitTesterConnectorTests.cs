using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class HitTesterConnectorTests
{
    private static readonly DiagramDocument Document = ConnectorRouteTests.TwoShapes(200) with
    {
        Shapes =
        [
            .. ConnectorRouteTests.TwoShapes(200).Shapes,
            new GeometricShape { Id = "under", X = 180, Y = 0, Width = 40, Height = 50 },
        ],
        Connectors = [ConnectorRouteTests.AToB(ConnectorRouting.Straight)],
    };

    [Fact]
    public void APointNearTheLine_HitsTheConnector()
    {
        Assert.Equal("c", HitTester.ConnectorAt(Document, new Point2D(150, 28), 4)?.Id);
        Assert.Null(HitTester.ConnectorAt(Document, new Point2D(150, 35), 4));
    }

    [Fact]
    public void Connectors_AreHitBeforeTheShapesUnderThem()
    {
        Assert.Equal("c", HitTester.ElementAt(Document, new Point2D(200, 25), 4));
        Assert.Equal("under", HitTester.ElementAt(Document, new Point2D(200, 45), 4));
        Assert.Null(HitTester.ElementAt(Document, new Point2D(150, 200), 4));
    }

    [Fact]
    public void AnArea_TakesTheConnectorsWithAPointInIt()
    {
        // Across the middle of a straight line, which has no point there.
        Assert.Equal(["c"], HitTester.ElementsIn(Document, new Rect2D(140, 10, 20, 30)));
        Assert.Equal(["a", "c"], HitTester.ElementsIn(Document, new Rect2D(90, 20, 20, 10)));
        Assert.Empty(HitTester.ElementsIn(Document, new Rect2D(140, 30, 20, 10)));
    }

    [Fact]
    public void ARubberBand_PrefersShapes_AndTakesConnectorsOnlyWhenItHoldsNoShape()
    {
        Assert.Equal(["a"], HitTester.MarqueeSelection(Document, new Rect2D(90, 20, 20, 10)));
        Assert.Equal(["c"], HitTester.MarqueeSelection(Document, new Rect2D(140, 10, 20, 30)));
        Assert.Equal(["a", "b", "under"], HitTester.MarqueeSelection(Document, new Rect2D(-10, -10, 500, 100)));
        Assert.Empty(HitTester.MarqueeSelection(Document, new Rect2D(140, 30, 20, 10)));
    }

    [Fact]
    public void TheDiagramsBounds_HoldAFreeEnd()
    {
        DiagramDocument document = ConnectorRouteTests.TwoShapes(200) with
        {
            Connectors = [ConnectorRouteTests.AToB() with { Target = ConnectorEnd.Free(new Point2D(600, 400)) }],
        };

        Rect2D bounds = DiagramBounds.Of(document)!.Value;

        Assert.Equal(600, bounds.Right, 6);
        Assert.Equal(400, bounds.Bottom, 6);
    }
}
