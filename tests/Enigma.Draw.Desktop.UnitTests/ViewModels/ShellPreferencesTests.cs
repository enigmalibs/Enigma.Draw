using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Configuration;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

/// <summary>
/// The shell settings: each change is told to the window, and written once.
/// </summary>
public sealed class ShellPreferencesTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly FakeSettingsWriter _writer = new();
    private readonly AppSettings _settings;
    private readonly ShellPreferences _preferences;
    private readonly List<string?> _announced = [];

    public ShellPreferencesTests()
    {
        IConfig<AppSettings> config = SettingsLoader.Load(_folder.PathOf(AppPaths.SettingsFileName)).Config;
        _settings = config.Value;
        _preferences = new ShellPreferences(config, _writer);
        _preferences.PropertyChanged += (_, e) => _announced.Add(e.PropertyName);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void TheDefaults_AreTheWindowsUsualLayout()
    {
        Assert.Equal(ShellMenuBarPlacement.BelowTitleBar, _preferences.MenuBarPosition);
        Assert.Equal((Dock.Left, NavigationDisplayMode.SmallIconWithTooltip), (_preferences.NavigationBarDock, _preferences.NavigationDisplayMode));
        Assert.Equal((true, true), (_preferences.ShowWindowTitle, _preferences.ShowStatusBar));
        Assert.Equal(new CornerRadius(6), _preferences.CornerRadius);
    }

    [Fact]
    public async Task EachChange_IsAnnounced_AndWrittenOnce()
    {
        await _preferences.SetMenuBarPlacementAsync(MenuBarPlacement.InTitleBar);
        AssertChanged(1, "MenuBarPlacement", "MenuBarPosition");
        Assert.Equal((MenuBarPlacement.InTitleBar, ShellMenuBarPlacement.InTitleBar), (_settings.MenuBarPlacement, _preferences.MenuBarPosition));

        await _preferences.SetNavigationBarSideAsync(NavigationBarSide.Top);
        AssertChanged(2, "NavigationBarSide", "NavigationBarDock");
        Assert.Equal((NavigationBarSide.Top, Dock.Top), (_settings.NavigationBarSide, _preferences.NavigationBarDock));

        await _preferences.SetNavigationBarDisplayAsync(NavigationBarDisplay.LargeIcon);
        AssertChanged(3, "NavigationBarDisplay", "NavigationDisplayMode");
        Assert.Equal((NavigationBarDisplay.LargeIcon, NavigationDisplayMode.LargeIconWithTooltip), (_settings.NavigationBarDisplay, _preferences.NavigationDisplayMode));

        await _preferences.SetShowWindowTitleAsync(false);
        AssertChanged(4, "ShowWindowTitle");
        await _preferences.SetShowStatusBarAsync(false);
        AssertChanged(5, "ShowStatusBar");
        Assert.Equal((false, false), (_settings.ShowWindowTitle, _settings.ShowStatusBar));

        await _preferences.SetWindowCornerRadiusAsync(12);
        AssertChanged(6, "WindowCornerRadius", "CornerRadius");
        Assert.Equal((12, new CornerRadius(12)), (_settings.WindowCornerRadius, _preferences.CornerRadius));
    }

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(99, 16)]
    public async Task ARadiusOutOfRange_BecomesTheNearestAllowed_SoTheFileStillLoads(int radius, int expected)
    {
        await _preferences.SetWindowCornerRadiusAsync(radius);

        Assert.Equal(expected, _settings.WindowCornerRadius);
    }

    private void AssertChanged(int saves, params string[] properties)
    {
        Assert.Equal(properties, _announced);
        Assert.Equal(saves, _writer.Saves);
        _announced.Clear();
    }
}
