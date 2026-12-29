using System;
using System.Linq;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class ShapeGeometryTests
{
    public static TheoryData<ShapeKind> Kinds => [.. Enum.GetValues<ShapeKind>()];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryKind_HasAClosedOutlineInsideItsBox(ShapeKind kind)
    {
        GeometricShape shape = new() { Id = "a", Width = 140, Height = 70, Kind = kind };

        PathData outline = ShapeGeometry.Outline(shape);

        Assert.Equal(PathVerb.MoveTo, outline.Segments[0].Verb);
        Assert.Equal(PathVerb.Close, outline.Segments[^1].Verb);
        Assert.All(
            outline.Segments.Where(segment => segment.Verb != PathVerb.Close),
            segment =>
            {
                Assert.InRange(segment.Point.X, 0, 140);
                Assert.InRange(segment.Point.Y, 0, 70);
            });
    }

    [Theory]
    [InlineData(12, "M 12 0 L 108 0 A 12 12 0 0 1 120 12")]
    [InlineData(500, "M 30 0 L 90 0 A 30 30 0 0 1 120 30")]
    [InlineData(-4, "M 0 0 L 120 0 L 120 60 L 0 60 Z")]
    public void TheCornerRadius_IsClampedToHalfTheShortSide(double radius, string expectedStart)
    {
        GeometricShape shape = new() { Id = "a", Kind = ShapeKind.Rectangle, CornerRadius = radius };

        Assert.StartsWith(expectedStart, ShapeGeometry.Outline(shape).ToSvg(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ShapeKind.Cylinder)]
    [InlineData(ShapeKind.PredefinedProcess)]
    [InlineData(ShapeKind.Note)]
    public void SomeKinds_HaveDetails(ShapeKind kind)
        => Assert.NotNull(ShapeGeometry.Details(new GeometricShape { Id = "a", Kind = kind }));

    [Fact]
    public void ADiamond_TouchesTheMiddleOfEachSide()
        => Assert.Equal(
            "M 60 0 L 120 30 L 60 60 L 0 30 Z",
            ShapeGeometry.Outline(new GeometricShape { Id = "a", Kind = ShapeKind.Diamond }).ToSvg());
}
