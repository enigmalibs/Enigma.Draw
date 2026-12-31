using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Draw.Core;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Microsoft.Extensions.Logging;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Reads and writes diagram files through an <see cref="IDiagramStore"/>, reporting failures.
/// </summary>
public sealed class DocumentFiles : IDocumentFiles
{
    private readonly IDiagramStore _store;
    private readonly IMessageService _messages;
    private readonly StatusMessages _status;
    private readonly ILogger<DocumentFiles> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentFiles"/> class.
    /// </summary>
    /// <param name="store">Reads and writes the files.</param>
    /// <param name="messages">Shows a failure.</param>
    /// <param name="status">Where a save is announced.</param>
    /// <param name="logger">Where a failure is logged.</param>
    public DocumentFiles(IDiagramStore store, IMessageService messages, StatusMessages status, ILogger<DocumentFiles> logger)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _status = status ?? throw new ArgumentNullException(nameof(status));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<DiagramDocument?> TryLoadAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        try
        {
            return await _store.LoadAsync(path);
        }
        catch (Exception exception) when (exception is DiagramFormatException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Could not open {Path}.", path);
            await _messages.ShowErrorAsync($"Could not open {Path.GetFileName(path)}", ReasonFor(exception));

            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> TrySaveAsync(string path, DiagramDocument document)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(document);

        try
        {
            await _store.SaveAsync(path, document);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Could not save {Path}.", path);
            await _messages.ShowErrorAsync($"Could not save {Path.GetFileName(path)}", ReasonFor(exception));

            return false;
        }

        _status.Show($"Saved {path}");

        return true;
    }

    /// <inheritdoc />
    public Task ReportOpenElsewhereAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return _messages.ShowErrorAsync(
            $"Could not save {Path.GetFileName(path)}",
            "This file is open in another tab. Close that tab first, or choose another name.");
    }

    /// <summary>
    /// What the user is told about a failure.
    /// </summary>
    /// <param name="exception">The failure.</param>
    /// <returns>One or two sentences.</returns>
    internal static string ReasonFor(Exception exception) => exception switch
    {
        DiagramFormatException { Error: DiagramFormatError.NotADiagram } => $"The file is not an {AppInfo.DisplayName} diagram.",
        DiagramFormatException { Error: DiagramFormatError.NewerVersion } => $"It was saved by a newer version of {AppInfo.DisplayName}. Update the application to open it.",
        DiagramFormatException { Error: DiagramFormatError.TooLarge } => "The file is too large to be a diagram.",
        DiagramFormatException => "The file is damaged or is not a valid diagram.",
        FileNotFoundException or DirectoryNotFoundException => "File not found.",
        UnauthorizedAccessException => "You do not have permission to access this file.",
        _ => exception.Message,
    };
}
