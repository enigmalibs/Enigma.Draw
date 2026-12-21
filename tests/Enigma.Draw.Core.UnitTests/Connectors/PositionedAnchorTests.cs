using System;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

/// <summary>
/// An end placed at a point along a side: on the outline, in the shape's frame, and kept there.
/// </summary>
public sealed class PositionedAnchorTests
{
    private static GeometricShape Shape(ShapeKind kind) => new() { Id = "s", Kind = kind, X = 100, Y = 100, Width = 120, Height = 60 };

    private static void Near(Point2D expected, Point2D actual, int precision = 9)
    {
        Assert.Equal(expected.X, actual.X, precision);
        Assert.Equal(expected.Y, actual.Y, precision);
    }

    [Theory]
    [InlineData(AnchorSide.Top, 0.25, 130, 100)]
    [InlineData(AnchorSide.Bottom, 0.75, 190, 160)]
    [InlineData(AnchorSide.Left, 0.5, 100, 130)]
    [InlineData(AnchorSide.Right, 0.1, 220, 106)]
    [InlineData(AnchorSide.Top, 0, 100, 100)]
    [InlineData(AnchorSide.Top, 1, 220, 100)]
    [InlineData(AnchorSide.Left, 1, 100, 160)]
    public void OnARectangle_ItIsThatPointOfTheSide(AnchorSide side, double position, double x, double y)
        => Near(new Point2D(x, y), ConnectorGeometry.AnchorPoint(Shape(ShapeKind.Rectangle), side, position));

    [Fact]
    public void WithoutAPosition_ItIsTheUsualAnchor()
    {
        foreach (ShapeKind kind in Enum.GetValues<ShapeKind>())
        {
            foreach (AnchorSide side in new[] { AnchorSide.Top, AnchorSide.Right, AnchorSide.Bottom, AnchorSide.Left })
            {
                GeometricShape shape = Shape(kind);
                Assert.Equal(ConnectorGeometry.AnchorPoint(shape, side), ConnectorGeometry.AnchorPoint(shape, side, null));
            }
        }
    }

    [Theory]
    [InlineData(AnchorSide.Top, 0.25)]
    [InlineData(AnchorSide.Bottom, 0.8)]
    [InlineData(AnchorSide.Left, 0.3)]
    [InlineData(AnchorSide.Right, 0.6)]
    public void OnAnEllipse_ItIsOnTheEllipse(AnchorSide side, double position)
    {
        Point2D point = ConnectorGeometry.AnchorPoint(Shape(ShapeKind.Ellipse), side, position);

        // Sampled at 16 pieces a quarter turn: within a tenth of a unit of the true curve.
        double radial = Math.Sqrt(Math.Pow((point.X - 160) / 60, 2) + Math.Pow((point.Y - 130) / 30, 2));
        Assert.Equal(1, radial, 2);
        Assert.True(side switch
        {
            AnchorSide.Top => point.Y < 130 && Math.Abs(point.X - (100 + (position * 120))) < 1e-9,
            AnchorSide.Bottom => point.Y > 130,
            AnchorSide.Left => point.X < 160 && Math.Abs(point.Y - (100 + (position * 60))) < 1e-9,
            _ => point.X > 160,
        });
    }

    [Fact]
    public void OnADiamond_ItIsOnTheSlantedEdge()
        => Near(new Point2D(130, 115), ConnectorGeometry.AnchorPoint(Shape(ShapeKind.Diamond), AnchorSide.Top, 0.25));

    [Fact]
    public void OnATriangle_TheLeftSideIsTheSlantedEdge()
    {
        GeometricShape triangle = Shape(ShapeKind.Triangle);

        // Its left edge runs from (100, 160) up to the apex (160, 100): a quarter of the way down
        // (y = 115), it is 15 left of the apex.
        Near(new Point2D(145, 115), ConnectorGeometry.AnchorPoint(triangle, AnchorSide.Left, 0.25));
        Near(ConnectorGeometry.AnchorPoint(triangle, AnchorSide.Left), ConnectorGeometry.AnchorPoint(triangle, AnchorSide.Left, 0.5));
    }

    [Fact]
    public void OnARoundedCorner_ItIsOnTheCurve_NotTheBoxCorner()
    {
        GeometricShape rounded = Shape(ShapeKind.Rectangle) with { CornerRadius = 20 };

        Point2D point = ConnectorGeometry.AnchorPoint(rounded, AnchorSide.Top, 0);

        Near(new Point2D(100, 120), point, 6);
    }

    [Fact]
    public void ANonGeometricShape_UsesItsBox()
    {
        UmlClassifierShape classifier = new() { Id = "u", X = 0, Y = 0, Width = 200, Height = 100 };

        Near(new Point2D(150, 100), ConnectorGeometry.AnchorPoint(classifier, AnchorSide.Bottom, 0.75));
    }

    [Fact]
    public void ARotatedShape_TurnsThePointWithIt()
    {
        GeometricShape turned = Shape(ShapeKind.Rectangle) with { Rotation = 90 };

        // Turned a quarter clockwise about its centre (160, 130): its top runs down the right of the
        // turned box, from (190, 70) to (190, 190).
        Near(new Point2D(190, 100), ConnectorGeometry.AnchorPoint(turned, AnchorSide.Top, 0.25));
    }

    [Theory]
    [InlineData(-3, 100)]
    [InlineData(7, 220)]
    public void APositionOutsideTheSide_IsClampedToItsEnds(double position, double x)
        => Near(new Point2D(x, 100), ConnectorGeometry.AnchorPoint(Shape(ShapeKind.Rectangle), AnchorSide.Top, position));

    [Fact]
    public void ARoute_StartsAtThePositionedAnchor_AndKeepsItWhenTheShapeMovesAndResizes()
    {
        GeometricShape source = Shape(ShapeKind.Rectangle);
        GeometricShape target = new() { Id = "t", X = 500, Y = 100, Width = 80, Height = 60 };
        Connector connector = new()
        {
            Id = "c",
            Source = ConnectorEnd.Attached("s", AnchorSide.Top, 0.25),
            Target = ConnectorEnd.Attached("t"),
        };
        DiagramDocument document = DiagramDocument.Empty with { Shapes = [source, target], Connectors = [connector] };

        Assert.True(ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route));
        Near(new Point2D(130, 100), route.Start);

        DiagramDocument moved = document with { Shapes = [source with { X = 0, Y = 300, Width = 200 }, target] };
        Assert.True(ConnectorGeometry.TryRoute(connector, moved, out ConnectorRoute after));
        Near(new Point2D(50, 300), after.Start);
        Near(new Point2D(0, -1), (after.Control1 - after.Start).Normalized());
    }

    [Fact]
    public void OnAnAutomaticSide_ThePositionIsIgnored()
    {
        GeometricShape source = Shape(ShapeKind.Rectangle);
        GeometricShape target = new() { Id = "t", X = 500, Y = 100, Width = 80, Height = 60 };
        Connector connector = new()
        {
            Id = "c",
            Source = new ConnectorEnd { ShapeId = "s", Side = AnchorSide.Auto, Position = 0.1 },
            Target = ConnectorEnd.Attached("t"),
        };
        DiagramDocument document = DiagramDocument.Empty with { Shapes = [source, target], Connectors = [connector] };

        Assert.True(ConnectorGeometry.TryRoute(connector, document, out ConnectorRoute route));
        Near(ConnectorGeometry.AnchorPoint(source, AnchorSide.Right), route.Start);
    }
}
