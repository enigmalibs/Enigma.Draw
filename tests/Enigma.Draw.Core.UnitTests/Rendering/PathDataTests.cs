using System;
using System.Collections.Generic;
using System.Linq;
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

    [Fact]
    public void Flatten_KeepsLines_AndClosesAFigureWhereItStarted()
    {
        IReadOnlyList<IReadOnlyList<Point2D>> figures = new PathBuilder().Polygon(new(0, 0), new(10, 0), new(10, 5)).Build().Flatten();

        Assert.Equal([new Point2D(0, 0), new Point2D(10, 0), new Point2D(10, 5), new Point2D(0, 0)], Assert.Single(figures));
    }

    [Fact]
    public void Flatten_SplitsFigures_AtEachMove()
    {
        PathData path = new PathBuilder().MoveTo(0, 0).LineTo(1, 0).MoveTo(5, 5).LineTo(6, 5).Build();

        Assert.Equal(2, path.Flatten().Count);
    }

    [Fact]
    public void Flatten_SamplesACubic_FromItsStartToItsEnd()
    {
        PathData path = new PathBuilder().MoveTo(0, 0).CubicTo(new Point2D(0, 10), new Point2D(10, 10), new Point2D(10, 0)).Build();

        IReadOnlyList<Point2D> points = Assert.Single(path.Flatten(8));

        Assert.Equal(9, points.Count);
        Assert.Equal(new Point2D(10, 0), points[^1]);
        Assert.Equal(7.5, points[4].Y, 9);
        Assert.Equal(5, points[4].X, 9);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Flatten_PutsAnArc_OnItsEllipse_TurningTheRightWay(bool clockwise)
    {
        // Half an ellipse of radii 50 × 30 centred on (50, 30): clockwise on screen runs over the top.
        PathData path = new PathBuilder().MoveTo(0, 30).ArcTo(50, 30, largeArc: false, clockwise, new Point2D(100, 30)).Build();

        IReadOnlyList<Point2D> points = Assert.Single(path.Flatten());

        Assert.Equal(new Point2D(100, 30), points[^1]);
        Assert.All(points, point => Assert.Equal(1, Math.Pow((point.X - 50) / 50, 2) + Math.Pow((point.Y - 30) / 30, 2), 6));
        Assert.True(clockwise ? points.All(point => point.Y <= 30 + 1e-9) : points.All(point => point.Y >= 30 - 1e-9));
        Assert.Equal(33, points.Count);
    }

    [Fact]
    public void Flatten_GrowsTooSmallRadii_UntilTheArcReachesItsEnd()
    {
        PathData path = new PathBuilder().MoveTo(0, 0).ArcTo(1, 1, largeArc: false, clockwise: true, new Point2D(20, 0)).Build();

        IReadOnlyList<Point2D> points = Assert.Single(path.Flatten());

        Assert.All(points, point => Assert.Equal(10, (point - new Point2D(10, 0)).Length, 6));
    }
}
