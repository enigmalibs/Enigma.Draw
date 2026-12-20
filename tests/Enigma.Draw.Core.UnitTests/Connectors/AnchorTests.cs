using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class AnchorTests
{
    private static readonly GeometricShape Box = new() { Id = "b", X = 100, Y = 100, Width = 120, Height = 60 };

    private static void Near(Point2D expected, Point2D actual)
    {
        Assert.Equal(expected.X, actual.X, 9);
        Assert.Equal(expected.Y, actual.Y, 9);
    }

    [Theory]
    [InlineData(AnchorSide.Top, 160, 100, 0, -1)]
    [InlineData(AnchorSide.Right, 220, 130, 1, 0)]
    [InlineData(AnchorSide.Bottom, 160, 160, 0, 1)]
    [InlineData(AnchorSide.Left, 100, 130, -1, 0)]
    public void EachSide_IsTheMiddleOfItsEdge_FacingOut(AnchorSide side, double x, double y, double dx, double dy)
    {
        Near(new Point2D(x, y), ConnectorGeometry.AnchorPoint(Box, side));
        Near(new Point2D(dx, dy), ConnectorGeometry.OutwardDirection(Box, side));
    }

    [Fact]
    public void ARotatedShapes_TopAnchor_TurnsWithIt()
    {
        GeometricShape turned = Box with { Rotation = 90 };

        Point2D top = ConnectorGeometry.AnchorPoint(turned, AnchorSide.Top);

        Near(new Point2D(ShapeBounds.WorldAabb(turned).Right, 130), top);
        Near(new Point2D(1, 0), ConnectorGeometry.OutwardDirection(turned, AnchorSide.Top));
    }

    [Fact]
    public void ATrianglesSideAnchors_LieOnItsSlantedSides()
    {
        GeometricShape triangle = new() { Id = "t", Kind = ShapeKind.Triangle, Width = 120, Height = 60 };

        Near(new Point2D(30, 30), ConnectorGeometry.AnchorPoint(triangle, AnchorSide.Left));
        Near(new Point2D(90, 30), ConnectorGeometry.AnchorPoint(triangle, AnchorSide.Right));
    }

    [Theory]
    [InlineData(ShapeKind.Parallelogram)]
    [InlineData(ShapeKind.Trapezoid)]
    public void ASlantedShapesSideAnchors_LieOnItsOutline(ShapeKind kind)
    {
        GeometricShape slanted = new() { Id = "p", Kind = kind, Width = 120, Height = 60 };

        Near(new Point2D(15, 30), ConnectorGeometry.AnchorPoint(slanted, AnchorSide.Left));
        Near(new Point2D(105, 30), ConnectorGeometry.AnchorPoint(slanted, AnchorSide.Right));
    }

    [Fact]
    public void Auto_HasNoAnchor()
        => Assert.Throws<System.ArgumentOutOfRangeException>(() => ConnectorGeometry.AnchorPoint(Box, AnchorSide.Auto));
}
