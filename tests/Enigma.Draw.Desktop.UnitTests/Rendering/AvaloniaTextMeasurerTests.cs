using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Rendering;

[Collection(HeadlessCollection.Name)]
public sealed class AvaloniaTextMeasurerTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void WiderText_MeasuresWider()
        => fixture.Run(() =>
        {
            AvaloniaTextMeasurer measurer = new();
            TextStyle style = new(13);

            TextMetrics shortText = measurer.Measure("ab", style);
            TextMetrics longText = measurer.Measure("abcdefgh", style);

            Assert.True(longText.Width > shortText.Width);
            Assert.True(shortText.Height > 0);
            Assert.InRange(shortText.Baseline, 1, shortText.Height);
        });

    [Fact]
    public void ALargerFont_MeasuresTaller()
        => fixture.Run(() =>
        {
            AvaloniaTextMeasurer measurer = new();

            Assert.True(measurer.Measure("ab", new TextStyle(26)).Height > measurer.Measure("ab", new TextStyle(13)).Height);
        });
}
