using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

[Collection(HeadlessCollection.Name)]
public sealed class ErrorReporterTests(HeadlessAvaloniaFixture fixture)
{
    private readonly RecordingLogger<ErrorReporter> _logger = new();
    private readonly InvalidOperationException _failure = new("Developer text");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnError_IsLogged_AndShownInTheBar_FromAnyThread(bool fromTheThreadPool)
        => fixture.RunAsync(async () =>
        {
            InfoBar bar = new();
            Window window = new() { Content = bar };
            window.Show();
            InfoBarService bars = new();
            bars.RegisterHost(bar);
            ErrorReporter reporter = new(bars, new FailureText("/logs/app.log"), _logger);

            if (fromTheThreadPool)
            {
                await Task.Run(() => reporter.Report(_failure, "background"));
            }
            else
            {
                reporter.Report(_failure, "background");
            }

            await UiWait.UntilAsync(() => bar.IsOpen, "the bar opens");
            Assert.Equal("Something went wrong", bar.Title);
            Assert.Contains("/logs/app.log", bar.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("Developer text", bar.Message, StringComparison.Ordinal);
            Assert.Equal(InfoBarSeverity.Error, bar.Severity);
            Assert.Equal((LogLevel.Error, "Unhandled exception from background.", _failure), Assert.Single(_logger.Entries));

            window.Close();
        });

    [Fact]
    public void AnErrorBeforeTheWindowIsThere_IsLogged_AndDoesNotThrow()
        => fixture.RunAsync(async () =>
        {
            ErrorReporter reporter = new(new InfoBarService(), new FailureText("/logs/app.log"), _logger);

            reporter.Report(_failure, "dispatcher");

            await UiWait.UntilAsync(() => _logger.Entries.Count == 2, "the failure to show it is logged");
            Assert.Same(_failure, _logger.Entries[0].Exception);
            Assert.Equal((LogLevel.Warning, "The error could not be shown."), (_logger.Entries[1].Level, _logger.Entries[1].Message));
        });
}
