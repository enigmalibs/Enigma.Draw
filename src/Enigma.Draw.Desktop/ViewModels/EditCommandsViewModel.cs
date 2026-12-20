using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The Edit menu: undo, redo, delete and select all, on the active tab.
/// </summary>
public sealed class EditCommandsViewModel
{
    private readonly ActiveSession _active;

    /// <summary>
    /// Initializes a new instance of the <see cref="EditCommandsViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    public EditCommandsViewModel(ActiveSession active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));

        UndoCommand = new RelayCommand(() => Editor?.Undo(), () => Editor is { CanUndo: true } or { IsPreviewing: true });
        RedoCommand = new RelayCommand(() => Editor?.Redo(), () => Editor is { CanRedo: true } or { IsPreviewing: true });
        DeleteCommand = new RelayCommand(() => Editor?.DeleteSelection(), () => Editor is { Selection.IsEmpty: false });
        SelectAllCommand = new RelayCommand(
            () => Editor?.SelectAll(),
            () => Editor is { } editor && (editor.Document.Shapes.Count > 0 || editor.Document.Connectors.Count > 0));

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

    private DiagramEditor? Editor => _active.Current?.Editor;

    private void Refresh()
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        DeleteCommand.NotifyCanExecuteChanged();
        SelectAllCommand.NotifyCanExecuteChanged();
    }
}
