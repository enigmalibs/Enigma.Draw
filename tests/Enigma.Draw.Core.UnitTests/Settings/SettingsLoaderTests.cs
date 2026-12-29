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

    [Theory]
    [InlineData("{ not json at all")]
    [InlineData("{ \"Theme\": 42 }")]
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
