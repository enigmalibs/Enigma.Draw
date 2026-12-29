using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class ResolveSideTests
{
    private static readonly GeometricShape Square = new() { Id = "s", Width = 100, Height = 100 };

    [Theory]
    [InlineData(200, 50, AnchorSide.Right)]
    [InlineData(-100, 50, AnchorSide.Left)]
    [InlineData(50, 200, AnchorSide.Bottom)]
    [InlineData(50, -100, AnchorSide.Top)]
    public void ThePoint_PicksTheSideFacingIt(double x, double y, AnchorSide expected)
        => Assert.Equal(expected, ConnectorGeometry.ResolveSide(Square, new Point2D(x, y)));

    [Fact]
    public void AWideFlatShape_IsLeftByItsBottom_UnlessThePointIsWellToASide()
    {
        GeometricShape bar = new() { Id = "b", Width = 400, Height = 40 };

        Assert.Equal(AnchorSide.Bottom, ConnectorGeometry.ResolveSide(bar, new Point2D(300, 100)));
        Assert.Equal(AnchorSide.Right, ConnectorGeometry.ResolveSide(bar, new Point2D(900, 40)));
    }

    [Fact]
    public void ARotatedShape_ResolvesInItsOwnFrame()
        => Assert.Equal(AnchorSide.Top, ConnectorGeometry.ResolveSide(Square with { Rotation = 90 }, new Point2D(200, 50)));
}
