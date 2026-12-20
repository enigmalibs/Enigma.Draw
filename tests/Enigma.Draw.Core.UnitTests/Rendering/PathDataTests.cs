using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class PathDataTests
{
    [Fact]
    public void ToSvg_WritesEveryVerb()
    {
        PathData path = new PathBuilder()
            .MoveTo(0, 0)
            .LineTo(10.5, 0)
            .CubicTo(new Point2D(1, 2), new Point2D(3, 4), new Point2D(5, 6))
            .ArcTo(5, 7, largeArc: true, clockwise: false, new Point2D(8, 9))
            .Close()
            .Build();

        Assert.Equal("M 0 0 L 10.5 0 C 1 2 3 4 5 6 A 5 7 0 1 0 8 9 Z", path.ToSvg());
    }

    [Theory]
    [InlineData(1.0 / 3, "0.33")]
    [InlineData(2.675, "2.68")]
    [InlineData(-0.001, "0")]
    [InlineData(1e6, "1000000")]
    [InlineData(-12.5, "-12.5")]
    public void FormatNumber_IsInvariantWithAtMostTwoDecimals(double value, string expected)
        => Assert.Equal(expected, PathData.FormatNumber(value));

    [Fact]
    public void Polygon_ClosesTheFigure()
    {
        PathData path = new PathBuilder().Polygon(new(0, 0), new(1, 0), new(1, 1)).Build();

        Assert.Equal("M 0 0 L 1 0 L 1 1 Z", path.ToSvg());
    }
}
