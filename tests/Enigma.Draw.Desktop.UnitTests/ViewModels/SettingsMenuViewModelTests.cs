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
}
