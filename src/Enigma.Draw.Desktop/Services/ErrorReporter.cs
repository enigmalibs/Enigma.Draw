using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Logs an unhandled exception at <see cref="LogLevel.Error"/>, then shows it in the window's InfoBar.
/// </summary>
public sealed class ErrorReporter : IErrorReporter
{
    private readonly IInfoBarService _infoBars;
    private readonly FailureText _text;
    private readonly ILogger<ErrorReporter> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ErrorReporter"/> class.
    /// </summary>
    /// <param name="infoBars">The InfoBar host.</param>
    /// <param name="text">Words the error.</param>
    /// <param name="logger">Where the exception is logged.</param>
    public ErrorReporter(IInfoBarService infoBars, FailureText text, ILogger<ErrorReporter> logger)
    {
        _infoBars = infoBars ?? throw new ArgumentNullException(nameof(infoBars));
        _text = text ?? throw new ArgumentNullException(nameof(text));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public void Report(Exception exception, string source)
    {
        ArgumentNullException.ThrowIfNull(exception);

        _logger.LogError(exception, "Unhandled exception from {Source}.", source);

        // The bar belongs to the UI thread; a report may come from the finalizer or the thread pool.
        if (Dispatcher.UIThread.CheckAccess())
        {
            Show();
        }
        else
        {
            Dispatcher.UIThread.Post(Show);
        }
    }

    // Started, not awaited: the task completes when the user dismisses the bar. A failure to show it —
    // no host yet — is logged rather than reported again, which could only loop.
    private void Show()
    {
        Task shown = _infoBars.ShowAsync(bar =>
        {
            bar.Title = "Something went wrong";
            bar.Message = _text.Unexpected;
            bar.Severity = InfoBarSeverity.Error;
        });

        _ = shown.ContinueWith(
            failed => _logger.LogWarning(failed.Exception, "The error could not be shown."),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
