using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Configuration;
using Enigma.Draw.Core.Configuration;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

public sealed class SettingsWriterTests : IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly FakeMessageService _messages = new();
    private readonly RecordingLogger<SettingsWriter> _logger = new();
    private readonly string _path;
    private readonly IConfig<AppSettings> _settings;
    private readonly SettingsWriter _writer;

    public SettingsWriterTests()
    {
        _path = _folder.PathOf(AppPaths.SettingsFileName);
        _settings = SettingsLoader.Load(_path).Config;
        _writer = new SettingsWriter(_settings, _messages, new FailureText("/logs/app.log"), _logger);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task ASetting_IsReadBackAfterASave()
    {
        _settings.Value.ExportScale = 3;

        Assert.True(await SaveAsync());

        Assert.Equal(3, SettingsLoader.Load(_path).Config.Value.ExportScale);
        Assert.Empty(_messages.Errors);
    }

    [Fact]
    public async Task AFileThatCannotBeWritten_IsLoggedEachTime_ButToldOnce_AndTriedAgain()
    {
        // A folder where the file should be: no system lets a file replace it.
        File.Delete(_path);
        Directory.CreateDirectory(_path);

        Assert.False(await SaveAsync());
        Assert.False(await SaveAsync());

        (string title, string message) = Assert.Single(_messages.Errors);
        Assert.Equal("Settings could not be saved", title);
        Assert.StartsWith("Changes apply until the application closes, but will not be remembered. ", message, StringComparison.Ordinal);
        Assert.Equal([LogLevel.Error, LogLevel.Error], _logger.Entries.Select(entry => entry.Level));
        Assert.All(_logger.Entries, entry => Assert.Contains(_path, entry.Message, StringComparison.Ordinal));

        Directory.Delete(_path);
        Assert.True(await SaveAsync());
        Assert.True(File.Exists(_path));
    }

    [Fact]
    public async Task SavesAskedForTogether_AllSucceed()
        => Assert.DoesNotContain(false, await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(SaveAsync))));

    // Limited in time: a save that never lets the next one go must fail the test, not hang the run.
    private Task<bool> SaveAsync() => _writer.SaveAsync().WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
}
