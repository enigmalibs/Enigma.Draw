using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Configuration;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

/// <summary>
/// <em>Settings → Theme</em>: a choice applies at once, is written, and becomes the one marked.
/// </summary>
public sealed class SettingsMenuViewModelTests
{
    [Fact]
    public async Task ChoosingDark_AppliesSavesAndMarksOnlyDark()
    {
        using TempFolder folder = new();
        IConfig<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName)).Config;
        FakeSettingsWriter writer = new();
        FakeThemeService theme = new();
        SettingsMenuViewModel menu = new(settings, writer, theme);

        await menu.ThemeChoices.ChooseAsync("Dark");

        Assert.Equal([AppTheme.Dark], theme.Applied);
        Assert.Equal(1, writer.Saves);
        Assert.Equal(AppTheme.Dark, settings.Value.Theme);
        Assert.Equal(["Dark"], menu.ThemeChoices.Where(choice => choice.IsCurrent).Select(choice => choice.Header.Replace("_", string.Empty)));
    }

    [Fact]
    public void TheChoices_AreSystemDarkLight_WithSystemCurrentByDefault()
    {
        using TempFolder folder = new();
        IConfig<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName)).Config;
        SettingsMenuViewModel menu = new(settings, new FakeSettingsWriter(), new FakeThemeService());

        Assert.Equal(["System", "Dark", "Light"], menu.ThemeChoices.Select(choice => choice.Header.Replace("_", string.Empty)));
        Assert.True(menu.ThemeChoices.Choice("System").IsCurrent);
    }

    [Theory]
    [InlineData(AppTheme.System, true, AppTheme.Light)]
    [InlineData(AppTheme.System, false, AppTheme.Dark)]
    [InlineData(AppTheme.Dark, true, AppTheme.Light)]
    [InlineData(AppTheme.Light, false, AppTheme.Dark)]
    public async Task SwitchingTheTheme_ChoosesTheOneThatIsNotOnScreen_AndSavesIt(AppTheme chosen, bool isDark, AppTheme expected)
    {
        using TempFolder folder = new();
        IConfig<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName)).Config;
        settings.Value.Theme = chosen;
        FakeSettingsWriter writer = new();
        FakeThemeService theme = new() { IsDark = isDark };
        SettingsMenuViewModel menu = new(settings, writer, theme);

        await menu.SwitchThemeCommand.ExecuteAsync(null);

        Assert.Equal([expected], theme.Applied);
        Assert.Equal(expected, settings.Value.Theme);
        Assert.Equal(1, writer.Saves);
        Assert.True(menu.ThemeChoices.Choice(expected.ToString()).IsCurrent);
    }

    [Fact]
    public void TheSwitch_SaysWhatItDoes_AndFollowsTheSystem()
    {
        using TempFolder folder = new();
        IConfig<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName)).Config;
        FakeThemeService theme = new();
        SettingsMenuViewModel menu = new(settings, new FakeSettingsWriter(), theme);
        List<string?> announced = [];
        menu.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        Assert.Equal((false, "Switch to the dark theme"), (menu.IsDarkTheme, menu.SwitchThemeText));

        theme.IsDark = true;

        Assert.Equal((true, "Switch to the light theme"), (menu.IsDarkTheme, menu.SwitchThemeText));
        Assert.Equal(["IsDarkTheme", "SwitchThemeText"], announced);
    }

    [Fact]
    public async Task TogglingTheConnectionHandles_FlipsWritesAndNotifies()
    {
        using TempFolder folder = new();
        IConfig<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName)).Config;
        FakeSettingsWriter writer = new();
        SettingsMenuViewModel menu = new(settings, writer, new FakeThemeService());
        int notified = 0;
        menu.PropertyChanged += (_, e) => notified += e.PropertyName == nameof(SettingsMenuViewModel.ShowConnectionHandles) ? 1 : 0;

        Assert.True(menu.ShowConnectionHandles);

        await menu.ToggleConnectionHandlesCommand.ExecuteAsync(null);

        Assert.False(menu.ShowConnectionHandles);
        Assert.False(settings.Value.ShowConnectionHandles);
        Assert.Equal(1, writer.Saves);
        Assert.Equal(1, notified);

        await menu.ToggleConnectionHandlesCommand.ExecuteAsync(null);
        Assert.True(settings.Value.ShowConnectionHandles);
        Assert.Equal(2, writer.Saves);
    }
}
