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

    [Fact]
    public void ALargerFont_MeasuresWider()
        => fixture.Run(() =>
        {
            AvaloniaTextMeasurer measurer = new();

            Assert.True(measurer.Measure("abcdef", new TextStyle(24)).Width > measurer.Measure("abcdef", new TextStyle(13)).Width);
        });

    [Fact]
    public void AFamily_NamesTheTypeface_AndAMissingOneStillMeasures()
        => fixture.Run(() =>
        {
            Assert.Equal("DejaVu Serif", AvaloniaTextMeasurer.TypefaceOf(new TextStyle(13, FontFamily: "DejaVu Serif")).FontFamily.Name);
            Assert.Equal(global::Avalonia.Media.FontFamily.Default, AvaloniaTextMeasurer.TypefaceOf(new TextStyle(13)).FontFamily);
            Assert.Equal(global::Avalonia.Media.FontFamily.Default, AvaloniaTextMeasurer.FamilyOf("  "));

            TextMetrics metrics = new AvaloniaTextMeasurer().Measure("abc", new TextStyle(13, FontFamily: "No Such Font 4F2A"));

            Assert.True(metrics.Width > 0);
        });
}
