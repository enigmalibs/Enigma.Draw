using System;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Draw.Core.Editing;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// One open document: its session, the file it is bound to, and what its tab shows.
/// </summary>
public sealed class DocumentTabViewModel : ObservableObject
{
    private readonly int _untitledNumber;

    /// <summary>
    /// Initializes a new instance of the <see cref="DocumentTabViewModel"/> class.
    /// </summary>
    /// <param name="session">The document's session.</param>
    /// <param name="filePath">The file, or <see langword="null"/> for a new document.</param>
    /// <param name="untitledNumber">The number an untitled document is called by.</param>
    public DocumentTabViewModel(DiagramSession session, string? filePath, int untitledNumber)
    {
        Session = session ?? throw new ArgumentNullException(nameof(session));
        FilePath = filePath;
        _untitledNumber = untitledNumber;
        Session.Editor.Changed += OnEditorChanged;
    }

    /// <summary>
    /// Gets the document's session.
    /// </summary>
    public DiagramSession Session { get; }

    /// <summary>
    /// Gets or sets the file the document is bound to, or <see langword="null"/> while untitled.
    /// </summary>
    public string? FilePath
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(ToolTip));
                OnPropertyChanged(nameof(IsUntitled));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the document has no file yet.
    /// </summary>
    public bool IsUntitled => FilePath is null;

    /// <summary>
    /// Gets what the tab says: the file name, or <c>Untitled-n</c>.
    /// </summary>
    public string Title => FilePath is { } path
        ? Path.GetFileName(path)
        : string.Create(CultureInfo.InvariantCulture, $"Untitled-{_untitledNumber}");

    /// <summary>
    /// Gets the tab's tooltip: the full path, or the title.
    /// </summary>
    public string ToolTip => FilePath ?? Title;

    /// <summary>
    /// Gets a value indicating whether the document has unsaved changes.
    /// </summary>
    public bool IsDirty => Session.Editor.IsDirty;

    /// <summary>
    /// Gets a one-line summary of the document's content.
    /// </summary>
    public string Summary => string.Create(
        CultureInfo.InvariantCulture,
        $"{Session.Editor.Document.Shapes.Count} shapes, {Session.Editor.Document.Connectors.Count} connectors");

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsDirty));
        OnPropertyChanged(nameof(Summary));
    }
}
