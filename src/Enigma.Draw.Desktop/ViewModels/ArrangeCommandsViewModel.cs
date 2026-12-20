using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The Arrange menu: rotation of the selected shapes on the active tab.
/// </summary>
public sealed class ArrangeCommandsViewModel
{
    private readonly ActiveSession _active;

    /// <summary>
    /// Initializes a new instance of the <see cref="ArrangeCommandsViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    public ArrangeCommandsViewModel(ActiveSession active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));

        RotateClockwiseCommand = new RelayCommand(() => Editor?.RotateSelection(90), HasSelectedShape);
        RotateCounterClockwiseCommand = new RelayCommand(() => Editor?.RotateSelection(-90), HasSelectedShape);
        ResetRotationCommand = new RelayCommand(() => Editor?.ResetRotation(), HasSelectedShape);

        _active.StateChanged += (_, _) => Refresh();
    }

    /// <summary>Gets <em>Arrange → Rotate 90° Clockwise</em>.</summary>
    public RelayCommand RotateClockwiseCommand { get; }

    /// <summary>Gets <em>Arrange → Rotate 90° Counter-clockwise</em>.</summary>
    public RelayCommand RotateCounterClockwiseCommand { get; }

    /// <summary>Gets <em>Arrange → Reset Rotation</em>.</summary>
    public RelayCommand ResetRotationCommand { get; }

    private DiagramEditor? Editor => _active.Current?.Editor;

    private bool HasSelectedShape() => Editor is { } editor && editor.SelectedShapes.Count > 0;

    private void Refresh()
    {
        RotateClockwiseCommand.NotifyCanExecuteChanged();
        RotateCounterClockwiseCommand.NotifyCanExecuteChanged();
        ResetRotationCommand.NotifyCanExecuteChanged();
    }
}
