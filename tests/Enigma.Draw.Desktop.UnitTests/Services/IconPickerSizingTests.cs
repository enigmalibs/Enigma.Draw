using Avalonia;
using Enigma.Draw.Desktop.Services;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

public sealed class IconPickerSizingTests
{
    [Fact]
    public void ThePicker_TakesThreeQuartersOfTheWindow()
        => Assert.Equal(new Size(900, 600), IconPickerSizing.DialogSize(new Size(1200, 800), 360, 0));

    [Fact]
    public void ThePicker_IsWholePixels()
        => Assert.Equal(new Size(750, 375), IconPickerSizing.DialogSize(new Size(1001, 501), 360, 0));

    [Fact]
    public void ASmallWindow_StopsAtTheDialogsMinimums()
        => Assert.Equal(new Size(360, 300), IconPickerSizing.DialogSize(new Size(400, 200), 360, 300));

    [Fact]
    public void AnUnmeasuredWindow_FallsBackToTheMinimums()
        => Assert.Equal(new Size(360, 0), IconPickerSizing.DialogSize(new Size(double.NaN, double.PositiveInfinity), 360, double.NaN));
}
