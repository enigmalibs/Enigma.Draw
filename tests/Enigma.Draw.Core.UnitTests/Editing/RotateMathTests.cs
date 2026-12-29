using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class RotateMathTests
{
    [Theory]
    [InlineData(0, -10, 0)]
    [InlineData(10, 0, 90)]
    [InlineData(0, 10, 180)]
    [InlineData(-10, 0, 270)]
    public void AngleTo_IsZeroUp_AndClockwise(double dx, double dy, double expected)
        => Assert.Equal(expected, RotateMath.AngleTo(new Point2D(50, 50), new Point2D(50 + dx, 50 + dy)), 9);

    [Theory]
    [InlineData(37.4, InputModifiers.None, 37)]
    [InlineData(37.6, InputModifiers.None, 38)]
    [InlineData(37.6, InputModifiers.Control, 40)]
    [InlineData(37.6, InputModifiers.Shift, 45)]
    [InlineData(37.6, InputModifiers.Shift | InputModifiers.Control, 45)]
    [InlineData(359.7, InputModifiers.None, 0)]
    [InlineData(-10, InputModifiers.None, 350)]
    public void Snap_UsesTheModifiersStep_AndNormalizes(double degrees, InputModifiers modifiers, double expected)
        => Assert.Equal(expected, RotateMath.Snap(degrees, modifiers));
}
