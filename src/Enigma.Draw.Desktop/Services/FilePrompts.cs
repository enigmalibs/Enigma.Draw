using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Core.Serialization;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The file pickers, through the window's storage provider.
/// </summary>
public sealed class FilePrompts : IFilePrompts
{
    private static readonly FilePickerFileType Diagrams = new(DiagramFileType.DisplayName)
    {
        Patterns = [$"*{DiagramFileType.Extension}"],
        MimeTypes = [DiagramFileType.MimeType],
    };

    private readonly IFileDialogService _dialogs;

    /// <summary>
    /// Initializes a new instance of the <see cref="FilePrompts"/> class.
    /// </summary>
    /// <param name="dialogs">The file dialogs.</param>
    public FilePrompts(IFileDialogService dialogs)
        => _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> AskDiagramsToOpenAsync()
    {
        IEnumerable<string> chosen = await _dialogs.ShowOpenFileDialogAsync(
            title: "Open",
            allowMultiple: true,
            fileTypeFilter: [Diagrams, FilePickerFileTypes.All]);

        return [.. chosen];
    }

    /// <inheritdoc />
    public Task<string?> AskWhereToSaveAsync(string suggestedName)
        => _dialogs.ShowSaveFileDialogAsync(
            title: "Save As",
            suggestedFileName: suggestedName,
            defaultExtension: DiagramFileType.Extension.TrimStart('.'),
            showOverwritePrompt: true,
            fileTypeChoices: [Diagrams]);

    /// <inheritdoc />
    public Task<string?> AskWhereToExportAsync(string suggestedName, string extension, string typeDisplayName)
    {
        ArgumentException.ThrowIfNullOrEmpty(extension);

        return _dialogs.ShowSaveFileDialogAsync(
            title: "Export",
            suggestedFileName: suggestedName,
            defaultExtension: extension.TrimStart('.'),
            showOverwritePrompt: true,
            fileTypeChoices: [new FilePickerFileType(typeDisplayName) { Patterns = [$"*{extension}"] }]);
    }
}
