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
    public void TheWindow_HasItsMenuBelowTheTitle_AndSmallIconsOnTheLeft()
    {
        AppSettings settings = new();

        Assert.Equal(MenuBarPlacement.BelowTitleBar, settings.MenuBarPlacement);
        Assert.Equal((NavigationBarSide.Left, NavigationBarDisplay.SmallIcon), (settings.NavigationBarSide, settings.NavigationBarDisplay));
        Assert.Equal((true, true), (settings.ShowWindowTitle, settings.ShowStatusBar));
        Assert.Equal(6, settings.WindowCornerRadius);
    }

    [Fact]
    public void ThePanels_StartAtTheirDefaultWidths()
    {
        AppSettings settings = new();

        Assert.Equal((208d, 260d), (settings.PaletteWidth, settings.InspectorWidth));
        Assert.InRange(AppSettings.DefaultPaletteWidth, AppSettings.MinPaletteWidth, AppSettings.MaxPaletteWidth);
        Assert.InRange(AppSettings.DefaultInspectorWidth, AppSettings.MinInspectorWidth, AppSettings.MaxInspectorWidth);
    }
}
