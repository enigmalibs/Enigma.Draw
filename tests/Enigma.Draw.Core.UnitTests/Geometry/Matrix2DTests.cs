using Enigma.Draw.Core.Geometry;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Geometry;

public sealed class Matrix2DTests
{
    private const int Precision = 9;

    [Fact]
    public void Rotation_IsClockwiseOnScreen_AboutTheCentre()
    {
        Matrix2D rotation = Matrix2D.CreateRotation(90, new Point2D(10, 10));

        // A point to the right of the centre goes below it (Y down).
        Point2D turned = rotation.Transform(new Point2D(20, 10));

        Assert.Equal(10, turned.X, Precision);
        Assert.Equal(20, turned.Y, Precision);
        Assert.Equal(new Point2D(10, 10), rotation.Transform(new Point2D(10, 10)));
    }

    [Fact]
    public void Product_AppliesTheLeftOperandFirst()
    {
        Matrix2D translate = Matrix2D.CreateTranslation(10, 0);
        Matrix2D scale = Matrix2D.CreateScale(2, 2);

        Assert.Equal(new Point2D(22, 0), (translate * scale).Transform(new Point2D(1, 0)));
        Assert.Equal(new Point2D(12, 0), (scale * translate).Transform(new Point2D(1, 0)));
    }

    [Fact]
    public void Inverse_UndoesTheTransform()
    {
        Matrix2D transform = Matrix2D.CreateScale(2, 3) * Matrix2D.CreateRotation(30, new Point2D(5, 7)) * Matrix2D.CreateTranslation(-4, 9);

        Assert.True(transform.TryInvert(out Matrix2D inverse));

        Point2D back = inverse.Transform(transform.Transform(new Point2D(13, -2)));
        Assert.Equal(13, back.X, Precision);
        Assert.Equal(-2, back.Y, Precision);
    }

    [Fact]
    public void ASingularMatrix_HasNoInverse()
        => Assert.False(Matrix2D.CreateScale(0, 1).TryInvert(out _));

    [Theory]
    [InlineData(-90, 270)]
    [InlineData(360, 0)]
    [InlineData(725, 5)]
    [InlineData(0, 0)]
    public void Angles_NormalizeIntoRange(double degrees, double expected)
        => Assert.Equal(expected, Angles.Normalize(degrees), Precision);

    [Theory]
    [InlineData(1.125, 1.13)]
    [InlineData(-1.125, -1.13)]
    [InlineData(2.344, 2.34)]
    public void Rounding_KeepsTwoDecimalsAwayFromZero(double value, double expected)
        => Assert.Equal(expected, GeometryRounding.Round(value));
}
