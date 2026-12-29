using System;
using Enigma.Draw.Core.Geometry;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Geometry;

public sealed class Rect2DTests
{
    private static readonly Rect2D Box = new(10, 20, 100, 50);

    [Fact]
    public void Edges_AndCentre()
    {
        Assert.Equal(10, Box.Left);
        Assert.Equal(20, Box.Top);
        Assert.Equal(110, Box.Right);
        Assert.Equal(70, Box.Bottom);
        Assert.Equal(new Point2D(60, 45), Box.Center);
    }

    [Theory]
    [InlineData(10, 20, true)]
    [InlineData(110, 70, true)]
    [InlineData(60, 45, true)]
    [InlineData(9.9, 45, false)]
    [InlineData(60, 70.1, false)]
    public void Contains_IncludesTheEdges(double x, double y, bool expected)
        => Assert.Equal(expected, Box.Contains(new Point2D(x, y)));

    [Fact]
    public void Intersects_OverlappingAndTouching_ButNotApart()
    {
        Assert.True(Box.Intersects(new Rect2D(100, 60, 50, 50)));
        Assert.True(Box.Intersects(new Rect2D(110, 70, 5, 5)));
        Assert.False(Box.Intersects(new Rect2D(111, 20, 5, 5)));
    }

    [Fact]
    public void Union_CoversBoth()
        => Assert.Equal(new Rect2D(0, 0, 110, 70), Box.Union(new Rect2D(0, 0, 5, 5)));

    [Fact]
    public void Inflate_GrowsEverySide()
        => Assert.Equal(new Rect2D(5, 15, 110, 60), Box.Inflate(5));

    [Fact]
    public void FromPoints_AcceptsAnyCornerOrder()
        => Assert.Equal(new Rect2D(1, 2, 9, 8), Rect2D.FromPoints(new Point2D(10, 2), new Point2D(1, 10)));

    [Fact]
    public void Bounding_CoversEveryPoint_AndNeedsOne()
    {
        Assert.Equal(new Rect2D(-1, 0, 4, 5), Rect2D.Bounding([new Point2D(0, 0), new Point2D(-1, 5), new Point2D(3, 1)]));
        Assert.Throws<ArgumentException>(() => Rect2D.Bounding([]));
    }
}
