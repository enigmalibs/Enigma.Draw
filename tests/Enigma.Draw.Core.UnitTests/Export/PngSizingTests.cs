using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Geometry;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Export;

public sealed class PngSizingTests
{
    [Theory]
    [InlineData(1000, 800, 2)]
    [InlineData(2000, 2000, 4)]
    [InlineData(8192, 100, 2)]
    public void BelowTheLimits_TheScaleIsKept(double width, double height, double scale)
        => Assert.Equal(scale, PngSizing.Fit(new Size2D(width, height), scale));

    [Fact]
    public void ALongSide_LowersTheScale()
    {
        double scale = PngSizing.Fit(new Size2D(10_000, 200), 2);

        Assert.Equal(1.63, scale);
        Assert.True(PngSizing.PixelSize(new Size2D(10_000, 200), scale).Width <= PngSizing.MaxSide);
    }

    [Fact]
    public void ALargeArea_LowersTheScale()
    {
        Size2D content = new(6000, 6000);

        double scale = PngSizing.Fit(content, 3);

        (int width, int height) = PngSizing.PixelSize(content, scale);
        Assert.Equal(1.33, scale);
        Assert.True((long)width * height <= PngSizing.MaxPixels);
        Assert.True((long)PngSizing.PixelSize(content, scale + 0.01).Width * PngSizing.PixelSize(content, scale + 0.01).Height > PngSizing.MaxPixels);
    }

    [Fact]
    public void ThePixelSize_IsRoundedUp()
        => Assert.Equal((199, 124), PngSizing.PixelSize(new Size2D(132.4, 82.1), 1.5));

    [Theory]
    [InlineData(1_900_000, 82)]
    [InlineData(82, 1_900_000)]
    [InlineData(2_100_000, 2_100_000)]
    public void TheWidestDiagramAllowed_StillGivesAnImage_WithinTheLimits(double contentWidth, double contentHeight)
    {
        Size2D content = new(contentWidth, contentHeight);

        double scale = PngSizing.Fit(content, 2);

        (int width, int height) = PngSizing.PixelSize(content, scale);
        Assert.InRange(scale, 0.001, 0.01);
        Assert.InRange(width, 1, PngSizing.MaxSide);
        Assert.InRange(height, 1, PngSizing.MaxSide);
        Assert.InRange((long)width * height, 1, PngSizing.MaxPixels);
    }
}
