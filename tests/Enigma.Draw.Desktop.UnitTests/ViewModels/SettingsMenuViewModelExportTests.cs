using System.Linq;
using System.Threading.Tasks;
using Enigma.Configuration;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

/// <summary>
/// <em>Settings → Export</em>: each choice is set, written, and becomes the one marked.
/// </summary>
public sealed class SettingsMenuViewModelExportTests : System.IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly IConfig<AppSettings> _settings;
    private readonly FakeSettingsWriter _writer = new();
    private readonly SettingsMenuViewModel _menu;

    public SettingsMenuViewModelExportTests()
    {
        _settings = SettingsLoader.Load(_folder.PathOf(AppPaths.SettingsFileName)).Config;
        _menu = new SettingsMenuViewModel(_settings, _writer, new FakeThemeService());
    }

    public void Dispose() => _folder.Dispose();

    private static string[] Current(System.Collections.Generic.IReadOnlyList<MenuChoice> choices)
        => [.. choices.Where(choice => choice.IsCurrent).Select(choice => choice.Header.Replace("_", string.Empty))];

    [Fact]
    public void TheDefaults_Are2xSolidSameAsApp()
    {
        Assert.Equal(["1×", "2×", "3×", "4×"], _menu.ExportScaleChoices.Select(choice => choice.Header.Replace("_", string.Empty)));
        Assert.Equal(["2×"], Current(_menu.ExportScaleChoices));
        Assert.Equal(["Solid"], Current(_menu.ExportBackgroundChoices));
        Assert.Equal(["Same as App"], Current(_menu.ExportThemeChoices));
    }

    [Fact]
    public async Task EachChoice_IsSetAndWritten()
    {
        await _menu.ExportScaleChoices.ChooseAsync("4×");
        await _menu.ExportBackgroundChoices.ChooseAsync("Transparent");
        await _menu.ExportThemeChoices.ChooseAsync("Dark");

        Assert.Equal((4, ExportBackground.Transparent, ExportTheme.Dark), (_settings.Value.ExportScale, _settings.Value.ExportBackground, _settings.Value.ExportTheme));
        Assert.Equal(3, _writer.Saves);
        Assert.Equal(["4×"], Current(_menu.ExportScaleChoices));
        Assert.Equal(["Transparent"], Current(_menu.ExportBackgroundChoices));
        Assert.Equal(["Dark"], Current(_menu.ExportThemeChoices));
    }
}
