using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Controls;

/// <summary>
/// The palette's previews read in the foreground colour, not a faint gray that looks disabled.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShapeThumbnailContrastTests(HeadlessAvaloniaFixture fixture)
{
    // The channel value of the line pixel furthest from the background, over the whole control.
    private static int Ink(Control thumbnail, ThemeVariant variant, IBrush background)
    {
        Window window = new()
        {
            RequestedThemeVariant = variant,
            Content = new Border { Background = background, Child = thumbnail },
            Width = 100,
            Height = 100,
        };
        window.Show();
        window.UpdateLayout();
        bool dark = variant == ThemeVariant.Dark;
        int ink = dark ? 0 : 255;

        using (RenderedFrame frame = RenderedFrame.Capture(window))
        {
            for (int x = 0; x < (int)thumbnail.Bounds.Width; x++)
            {
                for (int y = 0; y < (int)thumbnail.Bounds.Height; y++)
                {
                    uint pixel = frame.At(thumbnail, new Point(x + 0.5, y + 0.5));
                    int green = (int)((pixel >> 8) & 0xFF);
                    ink = dark ? Math.Max(ink, green) : Math.Min(ink, green);
                }
            }
        }

        window.Close();

        return ink;
    }

    [Fact]
    public void ARectangle_IsOutlinedDark_OnALightPanel()
        => fixture.Run(() =>
        {
            int ink = Ink(new ShapeThumbnail { Shape = new GeometricShape { Id = "r" }, Width = 40, Height = 40 }, ThemeVariant.Light, Brushes.White);

            // The text colour #1E1F22 at a 1.25 px line gives about 44; the old gray #6F737A gave 204 as a
            // scaled-down hairline and still 123 at 1.25 px.
            Assert.True(ink < 80, $"Darkest outline pixel: {ink}.");
        });

    [Fact]
    public void ARectangle_IsOutlinedLight_OnADarkPanel()
        => fixture.Run(() =>
        {
            int ink = Ink(new ShapeThumbnail { Shape = new GeometricShape { Id = "r" }, Width = 40, Height = 40 }, ThemeVariant.Dark, Brushes.Black);

            // The text colour #DFE1E5 gives about 214; the old gray #9DA0A8 gave 85 as a hairline, 153 at 1.25 px.
            Assert.True(ink > 190, $"Brightest outline pixel: {ink}.");
        });

    [Fact]
    public void AConnector_IsDrawnDark_OnALightPanel()
        => fixture.Run(() =>
        {
            int ink = Ink(new ConnectorThumbnail { Kind = ConnectorKind.Arrow, Width = 40, Height = 24 }, ThemeVariant.Light, Brushes.White);

            // The arrowhead's solid fill: about 30 in the text colour #1E1F22, 80 in the old connector gray #4E5157.
            Assert.True(ink < 60, $"Darkest line pixel: {ink}.");
        });
}
