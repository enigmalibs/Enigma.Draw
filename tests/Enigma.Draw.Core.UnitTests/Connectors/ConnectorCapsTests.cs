using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class ConnectorCapsTests
{
    private static readonly Point2D Tip = new(100, 50);
    private static readonly Point2D Right = new(1, 0);

    [Theory]
    [InlineData(ConnectorCap.FilledArrow, true, 8, 90)]
    [InlineData(ConnectorCap.OpenArrow, false, 0, 90)]
    [InlineData(ConnectorCap.HollowTriangle, false, 12, 88)]
    [InlineData(ConnectorCap.HollowDiamond, false, 16, 84)]
    [InlineData(ConnectorCap.FilledDiamond, true, 16, 84)]
    public void EachCap_ReachesTheTip_WithItsFillAndInset(ConnectorCap cap, bool filled, double inset, double backX)
    {
        (PathData? path, bool isFilled, double capInset) = ConnectorCaps.Build(cap, Tip, Right);

        Assert.NotNull(path);
        Assert.Equal(filled, isFilled);
        Assert.Equal(inset, capInset);
        Point2D[] points = [.. path!.Segments.Where(segment => segment.Verb != PathVerb.Close).Select(segment => segment.Point)];
        Assert.Contains(Tip, points);
        Assert.Equal(backX, points.Min(point => point.X), 9);
        Assert.All(points, point => Assert.True(point.X <= Tip.X + 1e-9));
    }

    [Fact]
    public void None_IsNothing()
        => Assert.Equal(((PathData?)null, false, 0.0), ConnectorCaps.Build(ConnectorCap.None, Tip, Right));

    [Fact]
    public void ACap_FollowsTheDirection()
    {
        (PathData? path, _, _) = ConnectorCaps.Build(ConnectorCap.FilledArrow, Tip, new Point2D(0, 1));

        Assert.All(path!.Segments.Where(segment => segment.Verb != PathVerb.Close), segment => Assert.True(segment.Point.Y <= Tip.Y + 1e-9));
        Assert.Equal(40, path.Segments.Where(segment => segment.Verb != PathVerb.Close).Min(segment => segment.Point.Y), 9);
    }
}
