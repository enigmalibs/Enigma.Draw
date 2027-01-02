using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The open documents, one tab each, and the File commands over them.
/// </summary>
public sealed class WorkspaceViewModel : ObservableObject
{
    private static readonly StringComparer PathComparer =
        OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    private readonly IDocumentFiles _files;
    private readonly DiagramSessionFactory _sessions;
    private readonly IFilePrompts _prompts;
    private readonly IUnsavedChangesPrompt _unsaved;
    private readonly ActiveSession _active;
    private int _lastUntitledNumber;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorkspaceViewModel"/> class.
    /// </summary>
    /// <param name="files">Reads and writes the files.</param>
    /// <param name="sessions">Makes a document's session.</param>
    /// <param name="prompts">The file pickers.</param>
    /// <param name="unsaved">Asks about unsaved changes.</param>
    /// <param name="active">Told which session is the active tab's.</param>
    public WorkspaceViewModel(
        IDocumentFiles files,
        DiagramSessionFactory sessions,
        IFilePrompts prompts,
        IUnsavedChangesPrompt unsaved,
        ActiveSession active)
    {
        _files = files ?? throw new ArgumentNullException(nameof(files));
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        _prompts = prompts ?? throw new ArgumentNullException(nameof(prompts));
        _unsaved = unsaved ?? throw new ArgumentNullException(nameof(unsaved));
        _active = active ?? throw new ArgumentNullException(nameof(active));

        NewCommand = new RelayCommand(New);
        OpenCommand = new AsyncRelayCommand(OpenAsync);
        SaveCommand = new AsyncRelayCommand(() => SaveAsync(ActiveTab!), () => HasActiveTab);
        SaveAsCommand = new AsyncRelayCommand(() => SaveAsAsync(ActiveTab!), () => HasActiveTab);
        CloseTabCommand = new AsyncRelayCommand<DocumentTabViewModel?>(tab => TryCloseAsync(tab ?? ActiveTab), _ => HasActiveTab);
        CloseOtherTabsCommand = new AsyncRelayCommand<DocumentTabViewModel?>(tab => CloseOthersAsync(tab ?? ActiveTab), _ => Tabs.Count > 1);
        CloseAllTabsCommand = new AsyncRelayCommand<DocumentTabViewModel?>(_ => TryCloseAllAsync(), _ => HasActiveTab);
        NextTabCommand = new RelayCommand(() => Cycle(1), () => Tabs.Count > 1);
        PreviousTabCommand = new RelayCommand(() => Cycle(-1), () => Tabs.Count > 1);

        Tabs.CollectionChanged += (_, _) => RefreshCommands();
    }

    /// <summary>
    /// Raised when a command is about a tab — it opens, shows or closes one — so that the diagrams have to be on screen.
    /// </summary>
    public event EventHandler? DiagramsRequested;

    /// <summary>
    /// Gets the open documents, in tab order.
    /// </summary>
    public ObservableCollection<DocumentTabViewModel> Tabs { get; } = [];

    /// <summary>
    /// Gets or sets the tab shown.
    /// </summary>
    public DocumentTabViewModel? ActiveTab
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            // The text being typed belongs to the tab that is left.
            _active.CommitPendingInput();

            if (SetProperty(ref field, value))
            {
                _active.TitleSource = value is null ? null : () => value.Title;
                _active.Current = value?.Session;
                OnPropertyChanged(nameof(HasActiveTab));
                RefreshCommands();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether a tab is shown.
    /// </summary>
    public bool HasActiveTab => ActiveTab is not null;

    /// <summary>
    /// Gets a value indicating whether any open document has unsaved changes.
    /// </summary>
    public bool HasUnsavedChanges => Tabs.Any(tab => tab.IsDirty);

    /// <summary>Gets <em>File → New</em>.</summary>
    public RelayCommand NewCommand { get; }

    /// <summary>Gets <em>File → Open…</em>.</summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>Gets <em>File → Save</em>.</summary>
    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Gets <em>File → Save As…</em>.</summary>
    public AsyncRelayCommand SaveAsCommand { get; }

    /// <summary>Gets <em>Close</em> for a tab; <see langword="null"/> is the active tab.</summary>
    public AsyncRelayCommand<DocumentTabViewModel?> CloseTabCommand { get; }

    /// <summary>Gets <em>Close Others</em> for a tab; <see langword="null"/> is the active tab.</summary>
    public AsyncRelayCommand<DocumentTabViewModel?> CloseOtherTabsCommand { get; }

    /// <summary>Gets <em>Close All</em>.</summary>
    public AsyncRelayCommand<DocumentTabViewModel?> CloseAllTabsCommand { get; }

    /// <summary>Gets the command that shows the next tab.</summary>
    public RelayCommand NextTabCommand { get; }

    /// <summary>Gets the command that shows the previous tab.</summary>
    public RelayCommand PreviousTabCommand { get; }

    /// <summary>
    /// Opens the files the application was started with: each existing file in order, a missing one
    /// reported; and an untitled document when nothing could be opened.
    /// </summary>
    /// <param name="startup">The command line, read.</param>
    /// <returns>A task that completes once every file was tried.</returns>
    public async Task StartAsync(StartupFiles startup)
    {
        ArgumentNullException.ThrowIfNull(startup);

        // A missing file goes through the same load, which reports it as not found.
        await OpenFilesAsync([.. startup.Files.Select(file => file.Path)]);

        if (Tabs.Count == 0)
        {
            New();
        }
    }

    /// <summary>
    /// Opens files, each in its own tab; a file already open is shown instead, and one that cannot be
    /// read opens nothing.
    /// </summary>
    /// <param name="paths">The files, in order.</param>
    /// <returns>A task that completes once every file was tried.</returns>
    public async Task OpenFilesAsync(IReadOnlyList<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        foreach (string path in paths)
        {
            string fullPath = Path.GetFullPath(path);

            if (FindTab(fullPath) is { } open)
            {
                Show(open);
                continue;
            }

            if (await _files.TryLoadAsync(fullPath) is not { } document)
            {
                continue;
            }

            // The load awaited: the same file may have been opened meanwhile.
            if (FindTab(fullPath) is { } opened)
            {
                Show(opened);
                continue;
            }

            Add(new DocumentTabViewModel(_sessions.Create(document), fullPath, 0));
        }
    }

    /// <summary>
    /// Closes every tab, asking about each one with unsaved changes.
    /// </summary>
    /// <returns><see langword="false"/> when the user cancelled, or a save failed: the rest stays open.</returns>
    public async Task<bool> TryCloseAllAsync()
    {
        foreach (DocumentTabViewModel tab in Tabs.ToList())
        {
            if (!await TryCloseAsync(tab))
            {
                return false;
            }
        }

        return true;
    }

    private DocumentTabViewModel? FindTab(string fullPath)
        => Tabs.FirstOrDefault(tab => tab.FilePath is { } path && PathComparer.Equals(path, fullPath));

    // Untitled numbers count up for the window's life: a closed Untitled-1 is never reused.
    private void New() => Add(new DocumentTabViewModel(_sessions.Create(DiagramDocument.Empty), null, ++_lastUntitledNumber));

    private void Add(DocumentTabViewModel tab)
    {
        tab.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DocumentTabViewModel.IsDirty))
            {
                OnPropertyChanged(nameof(HasUnsavedChanges));
            }
        };

        Tabs.Add(tab);
        Show(tab);
    }

    // The tab may be the active one already, behind another page.
    private void Show(DocumentTabViewModel tab)
    {
        ActiveTab = tab;
        DiagramsRequested?.Invoke(this, EventArgs.Empty);
    }

    private async Task OpenAsync()
    {
        IReadOnlyList<string> paths = await _prompts.AskDiagramsToOpenAsync();

        await OpenFilesAsync(paths);
    }

    private Task<bool> SaveAsync(DocumentTabViewModel tab)
        => tab.FilePath is { } path ? WriteAsync(tab, path) : SaveAsAsync(tab);

    private async Task<bool> SaveAsAsync(DocumentTabViewModel tab)
    {
        string suggested = tab.FilePath is { } current
            ? Path.GetFileName(current)
            : tab.Title + DiagramFileType.Extension;

        if (await _prompts.AskWhereToSaveAsync(suggested) is not { } path)
        {
            return false;
        }

        string fullPath = Path.GetFullPath(path);

        // Two tabs on one file would each overwrite what the other saved.
        if (FindTab(fullPath) is { } other && other != tab)
        {
            await _files.ReportOpenElsewhereAsync(fullPath);

            return false;
        }

        if (!await WriteAsync(tab, fullPath))
        {
            return false;
        }

        tab.FilePath = fullPath;

        return true;
    }

    private async Task<bool> WriteAsync(DocumentTabViewModel tab, string path)
    {
        _active.CommitPendingInput();

        // The document as it is when the write starts is the one marked saved.
        DiagramDocument document = tab.Session.Editor.Document;

        if (!await _files.TrySaveAsync(path, document))
        {
            return false;
        }

        if (ReferenceEquals(tab.Session.Editor.Document, document))
        {
            tab.Session.Editor.MarkSaved();
        }

        return true;
    }

    private async Task<bool> TryCloseAsync(DocumentTabViewModel? tab)
    {
        if (tab is null || !Tabs.Contains(tab))
        {
            return true;
        }

        // A tab is never closed unseen, and the question is asked over the diagram it is about.
        DiagramsRequested?.Invoke(this, EventArgs.Empty);
        _active.CommitPendingInput();

        // Again after a save: an edit made while it was being written is not in the file.
        while (tab.IsDirty && Tabs.Contains(tab))
        {
            ActiveTab = tab;

            switch (await _unsaved.AskAsync(tab.Title))
            {
                case UnsavedChangesChoice.Cancel:
                    return false;
                case UnsavedChangesChoice.Save when !await SaveAsync(tab):
                    return false;
                case UnsavedChangesChoice.Discard:
                    Remove(tab);
                    return true;
            }
        }

        Remove(tab);

        return true;
    }

    private async Task CloseOthersAsync(DocumentTabViewModel? keep)
    {
        if (keep is null)
        {
            return;
        }

        foreach (DocumentTabViewModel tab in Tabs.Where(tab => tab != keep).ToList())
        {
            if (!await TryCloseAsync(tab))
            {
                return;
            }
        }

        ActiveTab = keep;
    }

    private void Remove(DocumentTabViewModel tab)
    {
        int index = Tabs.IndexOf(tab);

        // Another command closed it while this one was saving.
        if (index < 0)
        {
            return;
        }

        bool wasActive = ReferenceEquals(ActiveTab, tab);

        Tabs.RemoveAt(index);

        if (wasActive)
        {
            ActiveTab = Tabs.Count == 0 ? null : Tabs[Math.Min(index, Tabs.Count - 1)];
        }

        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    private void Cycle(int step)
    {
        if (Tabs.Count == 0)
        {
            return;
        }

        int index = ActiveTab is null ? 0 : Tabs.IndexOf(ActiveTab);
        Show(Tabs[(index + step + Tabs.Count) % Tabs.Count]);
    }

    private void RefreshCommands()
    {
        SaveCommand.NotifyCanExecuteChanged();
        SaveAsCommand.NotifyCanExecuteChanged();
        CloseTabCommand.NotifyCanExecuteChanged();
        CloseOtherTabsCommand.NotifyCanExecuteChanged();
        CloseAllTabsCommand.NotifyCanExecuteChanged();
        NextTabCommand.NotifyCanExecuteChanged();
        PreviousTabCommand.NotifyCanExecuteChanged();
    }
}
