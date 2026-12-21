using Avalonia.Media.Imaging;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Rendering;

[Collection(HeadlessCollection.Name)]
public sealed class PngRendererTests(HeadlessAvaloniaFixture fixture)
{
    // The export area of the red box is (-16, -16)–(116, 66): 132 × 82.
    private static readonly DiagramDocument RedBox = DiagramDocument.Empty with
    {
        Shapes = [new GeometricShape { Id = "a", Width = 100, Height = 50, Color = ShapeColor.Red }],
    };

    private static RenderTargetBitmap Render(DiagramTheme theme, bool background, double scale)
    {
        AvaloniaTextMeasurer measurer = new();

        return new PngRenderer().Render(RedBox, new DiagramRenderer(measurer), theme, measurer, background, scale)!;
    }

    [Theory]
    [InlineData(1, 132, 82)]
    [InlineData(2, 264, 164)]
    [InlineData(1.5, 198, 123)]
    public void TheImage_IsTheAreaTimesTheScale(double scale, int width, int height)
        => fixture.Run(() =>
        {
            using RenderTargetBitmap bitmap = Render(DiagramTheme.Light, background: true, scale);

            Assert.Equal((width, height), (bitmap.PixelSize.Width, bitmap.PixelSize.Height));
        });

    [Fact]
    public void ASolidBackground_IsTheCanvasColour_AndTheBoxItsFill()
        => fixture.Run(() =>
        {
            using RenderTargetBitmap bitmap = Render(DiagramTheme.Light, background: true, scale: 2);
            using BitmapPixels pixels = new(bitmap);

            Assert.Equal(BitmapPixels.Argb(DiagramTheme.Light.CanvasBackground), pixels.At(2, 2));
            Assert.Equal(BitmapPixels.Argb(DiagramTheme.Light.Resolve(ShapeColor.Red).Fill), pixels.At((50 + 16) * 2, (25 + 16) * 2));
        });

    [Fact]
    public void ATransparentBackground_IsTransparent()
        => fixture.Run(() =>
        {
            using RenderTargetBitmap bitmap = Render(DiagramTheme.Light, background: false, scale: 1);
            using BitmapPixels pixels = new(bitmap);

            Assert.Equal(0u, pixels.At(2, 2) >> 24);
            Assert.Equal(255u, pixels.At(66, 41) >> 24);
        });

    [Fact]
    public void TheDarkTheme_GivesTheDarkColours()
        => fixture.Run(() =>
        {
            using RenderTargetBitmap bitmap = Render(DiagramTheme.Dark, background: true, scale: 1);
            using BitmapPixels pixels = new(bitmap);

            Assert.Equal(BitmapPixels.Argb(DiagramTheme.Dark.CanvasBackground), pixels.At(2, 2));
            Assert.Equal(BitmapPixels.Argb(DiagramTheme.Dark.Resolve(ShapeColor.Red).Fill), pixels.At(66, 41));
        });

    [Fact]
    public void AnEmptyDocument_GivesNoImage()
        => fixture.Run(() =>
        {
            AvaloniaTextMeasurer measurer = new();

            Assert.Null(new PngRenderer().Render(DiagramDocument.Empty, new DiagramRenderer(measurer), DiagramTheme.Light, measurer, true, 2));
        });
}
