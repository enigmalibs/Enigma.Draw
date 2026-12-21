using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The Edit menu on the active tab: undo and redo, the clipboard, duplicate, delete, select all and
/// edit text.
/// </summary>
public sealed class EditCommandsViewModel
{
    /// <summary>Shown when the system clipboard cannot be used.</summary>
    public const string ClipboardUnavailable = "The clipboard is not available";

    /// <summary>Shown when the clipboard holds no shapes.</summary>
    public const string NothingToPaste = "Nothing to paste";

    private readonly ActiveSession _active;
    private readonly IClipboardService _clipboard;
    private readonly StatusMessages _status;

    /// <summary>
    /// Initializes a new instance of the <see cref="EditCommandsViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    /// <param name="clipboard">The system clipboard.</param>
    /// <param name="status">Where a clipboard failure is told.</param>
    public EditCommandsViewModel(ActiveSession active, IClipboardService clipboard, StatusMessages status)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        _status = status ?? throw new ArgumentNullException(nameof(status));

        UndoCommand = new RelayCommand(() => Editor?.Undo(), () => Editor is { CanUndo: true } or { IsPreviewing: true });
        RedoCommand = new RelayCommand(() => Editor?.Redo(), () => Editor is { CanRedo: true } or { IsPreviewing: true });
        DeleteCommand = new RelayCommand(() => Editor?.DeleteSelection(), HasSelection);
        SelectAllCommand = new RelayCommand(
            () => Editor?.SelectAll(),
            () => Editor is { } editor && (editor.Document.Shapes.Count > 0 || editor.Document.Connectors.Count > 0));
        CutCommand = new AsyncRelayCommand(CutAsync, HasSelection);
        CopyCommand = new AsyncRelayCommand(CopyAsync, HasSelection);
        PasteCommand = new AsyncRelayCommand(() => PasteAsync(null), () => Editor is not null);
        PasteHereCommand = new AsyncRelayCommand(() => PasteAsync(_active.Current?.Interaction.LastContextPoint), () => Editor is not null);
        DuplicateCommand = new RelayCommand(() => Editor?.DuplicateSelection(), HasSelection);
        EditTextCommand = new RelayCommand(
            () => _active.Current?.Interaction.RequestTextEdit(),
            () => Editor is { Selection.Count: 1, SelectedShapes: [GeometricShape] });

        _active.StateChanged += (_, _) => Refresh();
    }

    /// <summary>Gets <em>Edit → Undo</em>.</summary>
    public RelayCommand UndoCommand { get; }

    /// <summary>Gets <em>Edit → Redo</em>.</summary>
    public RelayCommand RedoCommand { get; }

    /// <summary>Gets <em>Edit → Delete</em>.</summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>Gets <em>Edit → Select All</em>.</summary>
    public RelayCommand SelectAllCommand { get; }

    /// <summary>Gets <em>Edit → Cut</em>.</summary>
    public AsyncRelayCommand CutCommand { get; }

    /// <summary>Gets <em>Edit → Copy</em>.</summary>
    public AsyncRelayCommand CopyCommand { get; }

    /// <summary>Gets <em>Edit → Paste</em>: offset from the copied shapes.</summary>
    public AsyncRelayCommand PasteCommand { get; }

    /// <summary>Gets the context menu's <em>Paste</em>: centred where the menu was opened (offset, like Paste, when none was).</summary>
    public AsyncRelayCommand PasteHereCommand { get; }

    /// <summary>Gets <em>Edit → Duplicate</em>.</summary>
    public RelayCommand DuplicateCommand { get; }

    /// <summary>Gets <em>Edit Text</em>: the in-place editor on the selected shape.</summary>
    public RelayCommand EditTextCommand { get; }

    private DiagramEditor? Editor => _active.Current?.Editor;

    private bool HasSelection() => Editor is { Selection.IsEmpty: false };

    private Task CopyAsync() => ToClipboardAsync(cut: false);

    private Task CutAsync() => ToClipboardAsync(cut: true);

    // The shapes are deleted only once the clipboard holds them, so a refusing clipboard loses nothing.
    private async Task ToClipboardAsync(bool cut)
    {
        if (Editor is not { } editor || editor.CopySelection() is not { } text)
        {
            return;
        }

        ImmutableHashSet<string> copied = editor.Selection;

        try
        {
            await _clipboard.SetTextAsync(text);
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            _status.Show(ClipboardUnavailable);
            return;
        }

        if (cut && editor.Selection.SetEquals(copied))
        {
            editor.DeleteSelection();
        }
    }

    private async Task PasteAsync(Core.Geometry.Point2D? worldCenter)
    {
        // Into the tab the command was given on, even if another becomes active meanwhile.
        if (Editor is not { } editor)
        {
            return;
        }

        string? text;

        try
        {
            text = await _clipboard.TryGetTextAsync();
        }
        catch (Exception exception) when (exception is ExternalException or InvalidOperationException)
        {
            _status.Show(ClipboardUnavailable);
            return;
        }

        if (!editor.Paste(text, worldCenter))
        {
            _status.Show(NothingToPaste);
        }
    }

    private void Refresh()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
        SelectAllCommand.NotifyCanExecuteChanged();
        CutCommand.NotifyCanExecuteChanged();
        CopyCommand.NotifyCanExecuteChanged();
        PasteCommand.NotifyCanExecuteChanged();
        PasteHereCommand.NotifyCanExecuteChanged();
        DuplicateCommand.NotifyCanExecuteChanged();
        EditTextCommand.NotifyCanExecuteChanged();
    }
}
