using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Controls;

[Collection(HeadlessCollection.Name)]
public sealed class ColorSwatchTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void TheCentre_IsTheThemesFill(string variantName)
        => fixture.Run(() =>
        {
            DiagramTheme theme = variantName == "Dark" ? DiagramTheme.Dark : DiagramTheme.Light;
            ColorSwatch swatch = new() { Color = ShapeColor.Teal };
            Window window = new()
            {
                Content = swatch,
                Width = 100,
                Height = 100,
                RequestedThemeVariant = variantName == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light,
            };
            window.Show();
            window.UpdateLayout();

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                ColorValue fill = theme.Resolve(ShapeColor.Teal).Fill;
                uint expected = ((uint)fill.A << 24) | ((uint)fill.R << 16) | ((uint)fill.G << 8) | fill.B;
                Assert.Equal(expected, frame.At(swatch, new Point(swatch.Bounds.Width / 2, swatch.Bounds.Height / 2)));
            }

            window.Close();
        });
}
