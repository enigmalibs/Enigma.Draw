using System.IO;
using Enigma.Draw.Core.Configuration;
using Enigma.Draw.Core.Settings;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Settings;

/// <summary>
/// Reading the settings file: a missing file is a first run, a valid one is honoured, and a broken one
/// must neither stop the application from starting nor be thrown away.
/// </summary>
public sealed class SettingsLoaderTests
{
    [Fact]
    public void AMissingFile_LoadsTheDefaults()
    {
        using TempSettingsFolder folder = new();

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.Null(result.Failure);
        Assert.Equal(AppTheme.System, result.Config.Value.Theme);
    }

    [Fact]
    public void AValidFile_IsRead()
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile("{ \"Theme\": \"Dark\" }");

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.Null(result.Failure);
        Assert.Equal(AppTheme.Dark, result.Config.Value.Theme);
    }

    [Theory]
    [InlineData("{ \"Theme\": \"Dark\" }", true)]
    [InlineData("{ \"ShowConnectionHandles\": false }", false)]
    public void TheConnectionHandlesSetting_IsReadAndDefaultsToOn(string json, bool expected)
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile(json);

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.Null(result.Failure);
        Assert.Equal(expected, result.Config.Value.ShowConnectionHandles);
    }

    [Fact]
    public void AFileWrittenBeforeTheShellSettings_Loads_WithTheirDefaults()
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile("""
            {
              "Theme": "Dark",
              "ShowGrid": false,
              "ShowPalette": true,
              "ShowInspector": true,
              "PaletteWidth": 300,
              "InspectorWidth": 260,
              "ShowConnectionHandles": true,
              "ExportScale": 3,
              "ExportBackground": "Solid",
              "ExportTheme": "SameAsApp"
            }
            """);

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);
        AppSettings settings = result.Config.Value;

        Assert.Null(result.Failure);
        Assert.Equal((AppTheme.Dark, false, 300d, 3), (settings.Theme, settings.ShowGrid, settings.PaletteWidth, settings.ExportScale));
        Assert.Equal(MenuBarPlacement.BelowTitleBar, settings.MenuBarPlacement);
        Assert.Equal((NavigationBarSide.Left, NavigationBarDisplay.SmallIcon), (settings.NavigationBarSide, settings.NavigationBarDisplay));
        Assert.Equal((true, true, 6), (settings.ShowWindowTitle, settings.ShowStatusBar, settings.WindowCornerRadius));
    }

    [Theory]
    [InlineData("{ not json at all")]
    [InlineData("{ \"Theme\": 42 }")]
    [InlineData("{ \"MenuBarPlacement\": \"Nowhere\" }")]
    [InlineData("{ \"NavigationBarSide\": 9 }")]
    [InlineData("{ \"NavigationBarDisplay\": \"Huge\" }")]
    [InlineData("{ \"WindowCornerRadius\": 17 }")]
    [InlineData("{ \"WindowCornerRadius\": -1 }")]
    public void ACorruptFile_IsQuarantinedAndTheDefaultsAreUsed(string json)
    {
        using TempSettingsFolder folder = new();
        folder.WriteSettingsFile(json);

        ConfigLoadResult<AppSettings> result = SettingsLoader.Load(folder.SettingsFile);

        Assert.NotNull(result.Failure);
        Assert.Equal(folder.QuarantinedSettingsFile, result.QuarantinedFilePath);
        Assert.False(result.PersistenceDisabled);
        Assert.False(File.Exists(folder.SettingsFile));
        Assert.Equal(json, File.ReadAllText(folder.QuarantinedSettingsFile));
        Assert.Equal(AppTheme.System, result.Config.Value.Theme);
    }
}
