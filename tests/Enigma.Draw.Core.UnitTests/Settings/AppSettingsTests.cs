using Enigma.Draw.Core.Settings;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Settings;

/// <summary>
/// The defaults a fresh install starts with.
/// </summary>
public sealed class AppSettingsTests
{
    [Fact]
    public void Theme_FollowsTheSystemByDefault()
        => Assert.Equal(AppTheme.System, new AppSettings().Theme);

    [Fact]
    public void ConnectionHandles_AreOnByDefault()
        => Assert.True(new AppSettings().ShowConnectionHandles);

    [Fact]
    public void ThePanels_StartAtTheirDefaultWidths()
    {
        AppSettings settings = new();

        Assert.Equal((208d, 260d), (settings.PaletteWidth, settings.InspectorWidth));
        Assert.InRange(AppSettings.DefaultPaletteWidth, AppSettings.MinPaletteWidth, AppSettings.MaxPaletteWidth);
        Assert.InRange(AppSettings.DefaultInspectorWidth, AppSettings.MinInspectorWidth, AppSettings.MaxInspectorWidth);
    }
}
