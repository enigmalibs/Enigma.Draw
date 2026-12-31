using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Reads and writes diagram files through an <see cref="IDiagramStore"/>, reporting failures.
/// </summary>
public sealed class DocumentFiles : IDocumentFiles
{
    private readonly IDiagramStore _store;
    private readonly FileFailures _failures;
    private readonly StatusMessages _status;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentFiles"/> class.
    /// </summary>
    /// <param name="store">Reads and writes the files.</param>
    /// <param name="failures">Reports a failure.</param>
    /// <param name="status">Where a save is announced.</param>
    public DocumentFiles(IDiagramStore store, FileFailures failures, StatusMessages status)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _failures = failures ?? throw new ArgumentNullException(nameof(failures));
        _status = status ?? throw new ArgumentNullException(nameof(status));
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
            await _failures.ReportAsync("open", path, exception);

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
            await _failures.ReportAsync("save", path, exception);

            return false;
        }

        _status.Show($"Saved {path}");

        return true;
    }

    /// <inheritdoc />
    public Task ReportOpenElsewhereAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return _failures.ShowAsync("save", path, "This file is open in another tab. Close that tab first, or choose another name.");
    }
}
