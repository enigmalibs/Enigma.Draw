using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class ConnectorRouteTests
{
    internal static DiagramDocument TwoShapes(double gap) => DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", X = 0, Y = 0, Width = 100, Height = 50 },
            new GeometricShape { Id = "b", X = 100 + gap, Y = 0, Width = 100, Height = 50 },
        ],
    };

    internal static Connector AToB(ConnectorRouting routing = ConnectorRouting.Bezier)
        => new() { Id = "c", Routing = routing, Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") };

    private static ConnectorRoute Route(Connector connector, DiagramDocument document)
    {
        Assert.True(ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route));

        return route;
    }

    [Fact]
    public void AStraightRoute_JoinsTheFacingAnchors()
    {
        ConnectorRoute route = Route(AToB(ConnectorRouting.Straight), TwoShapes(200));

        Assert.False(route.IsBezier);
        Assert.Equal(new Point2D(100, 25), route.Start);
        Assert.Equal(new Point2D(300, 25), route.End);
        Assert.Equal([route.Start, route.End], route.Flatten());
        Assert.Equal(new Point2D(1, 0), route.TangentAt(0.3));
    }

    [Theory]
    [InlineData(200, 100)]
    [InlineData(40, 30)]
    [InlineData(1000, 150)]
    public void ABezierRoute_LeavesEachSidePerpendicularly_AtAClampedDistance(double gap, double distance)
    {
        ConnectorRoute route = Route(AToB(), TwoShapes(gap));

        Assert.True(route.IsBezier);
        Assert.Equal(route.Start + new Point2D(distance, 0), route.Control1);
        Assert.Equal(route.End - new Point2D(distance, 0), route.Control2);
        Assert.Equal(route.Start, route.PointAt(0));
        Assert.Equal(route.End, route.PointAt(1));
        Assert.Equal(new Point2D(1, 0), route.TangentAt(0));
        Assert.Equal(new Point2D(1, 0), route.TangentAt(1));
        Assert.Equal(25, route.Flatten().Count);
    }

    [Fact]
    public void AFreeEnd_IsItsPoint_WithAControlPointAThirdOfTheWay()
    {
        Connector connector = AToB() with { Target = ConnectorEnd.Free(new Point2D(300, 200)) };

        ConnectorRoute route = Route(connector, TwoShapes(200));

        Assert.Equal(new Point2D(50, 50), route.Start); // the bottom faces the point
        double distance = System.Math.Clamp((route.End - route.Start).Length / 2, 30, 150);
        Assert.Equal(new Point2D(50, 50 + distance), route.Control1);
        Assert.Equal(new Point2D(300, 200), route.End);
        Assert.Equal(route.End + ((route.Start - route.End) / 3), route.Control2);
    }

    [Fact]
    public void AFixedSide_IsKept()
    {
        Connector connector = AToB() with { Source = ConnectorEnd.Attached("a", AnchorSide.Top) };

        Assert.Equal(new Point2D(50, 0), Route(connector, TwoShapes(200)).Start);
    }

    [Fact]
    public void AMissingShape_HasNoRoute()
        => Assert.False(ConnectorGeometry.TryRoute(AToB() with { Target = ConnectorEnd.Attached("gone") }, TwoShapes(200), out _));

    [Fact]
    public void EndsLessThanAUnitApart_HaveNoRoute()
    {
        Connector connector = new() { Id = "c", Source = ConnectorEnd.Free(new Point2D(10, 10)), Target = ConnectorEnd.Free(new Point2D(10.5, 10)) };

        Assert.False(ConnectorGeometry.TryRoute(connector, DiagramDocument.Empty, out _));
    }

    [Fact]
    public void TheBounds_HoldTheWholeCurve()
    {
        ConnectorRoute route = Route(AToB() with { Target = ConnectorEnd.Attached("b", AnchorSide.Bottom) }, TwoShapes(200));

        foreach (Point2D point in route.Flatten(100))
        {
            Assert.True(route.Bounds.Inflate(0.5).Contains(point));
        }
    }
}
