using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Tells the user, and the log, that a file could not be opened or written.
/// </summary>
public sealed class FileFailures
{
    private readonly IMessageService _messages;
    private readonly FailureText _text;
    private readonly ILogger<FileFailures> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FileFailures"/> class.
    /// </summary>
    /// <param name="messages">Shows a failure.</param>
    /// <param name="text">Words a failure.</param>
    /// <param name="logger">Where a failure is logged.</param>
    public FileFailures(IMessageService messages, FailureText text, ILogger<FileFailures> logger)
    {
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _text = text ?? throw new ArgumentNullException(nameof(text));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Logs a failure and shows it.
    /// </summary>
    /// <param name="action">What could not be done: <c>open</c>, <c>save</c> or <c>export</c>.</param>
    /// <param name="path">The file.</param>
    /// <param name="exception">The failure.</param>
    /// <returns>A task that completes once the user has read it.</returns>
    public Task ReportAsync(string action, string path, Exception exception)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(exception);

        _logger.LogWarning(exception, "Could not {Action} {Path}.", action, path);

        return ShowAsync(action, path, _text.ReasonFor(exception));
    }

    /// <summary>
    /// Shows why something was not tried. Nothing failed, so nothing is logged.
    /// </summary>
    /// <param name="action">What was not done.</param>
    /// <param name="path">The file.</param>
    /// <param name="reason">Why, and what the user can do.</param>
    /// <returns>A task that completes once the user has read it.</returns>
    public Task ShowAsync(string action, string path, string reason)
        => _messages.ShowErrorAsync($"Could not {action} {Path.GetFileName(path)}", reason);
}
