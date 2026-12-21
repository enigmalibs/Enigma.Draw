using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The Arrange menu: aligning, spacing, stacking, pinning and rotating the selected shapes on the active tab.
/// </summary>
public sealed class ArrangeCommandsViewModel : ObservableObject
{
    private readonly ActiveSession _active;
    private readonly List<RelayCommand> _commands = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="ArrangeCommandsViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    public ArrangeCommandsViewModel(ActiveSession active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));

        AlignLeftCommand = Command(() => Editor?.Align(Alignment.Left), 2);
        AlignCenterCommand = Command(() => Editor?.Align(Alignment.HorizontalCenter), 2);
        AlignRightCommand = Command(() => Editor?.Align(Alignment.Right), 2);
        AlignTopCommand = Command(() => Editor?.Align(Alignment.Top), 2);
        AlignMiddleCommand = Command(() => Editor?.Align(Alignment.VerticalCenter), 2);
        AlignBottomCommand = Command(() => Editor?.Align(Alignment.Bottom), 2);
        DistributeHorizontallyCommand = Command(() => Editor?.Distribute(DistributeAxis.Horizontal), 3);
        DistributeVerticallyCommand = Command(() => Editor?.Distribute(DistributeAxis.Vertical), 3);
        BringToFrontCommand = Command(() => Editor?.BringToFront(), 1);
        SendToBackCommand = Command(() => Editor?.SendToBack(), 1);
        TogglePinCommand = Command(() => Editor?.TogglePinned(), 1);
        RotateClockwiseCommand = Command(() => Editor?.RotateSelection(90), 1);
        RotateCounterClockwiseCommand = Command(() => Editor?.RotateSelection(-90), 1);
        ResetRotationCommand = Command(() => Editor?.ResetRotation(), 1);
        DistributeConnectionPointsCommand = ConnectionPointsCommand(ConnectionPointArrangement.Distribute);
        RegroupConnectionPointsCommand = ConnectionPointsCommand(ConnectionPointArrangement.Regroup);
        ResetConnectionPointsCommand = ConnectionPointsCommand(ConnectionPointArrangement.Automatic);

        _active.StateChanged += (_, _) => Refresh();
    }

    /// <summary>Gets <em>Arrange → Align → Left</em>.</summary>
    public RelayCommand AlignLeftCommand { get; }

    /// <summary>Gets <em>Arrange → Align → Centre</em>.</summary>
    public RelayCommand AlignCenterCommand { get; }

    /// <summary>Gets <em>Arrange → Align → Right</em>.</summary>
    public RelayCommand AlignRightCommand { get; }

    /// <summary>Gets <em>Arrange → Align → Top</em>.</summary>
    public RelayCommand AlignTopCommand { get; }

    /// <summary>Gets <em>Arrange → Align → Middle</em>.</summary>
    public RelayCommand AlignMiddleCommand { get; }

    /// <summary>Gets <em>Arrange → Align → Bottom</em>.</summary>
    public RelayCommand AlignBottomCommand { get; }

    /// <summary>Gets <em>Arrange → Distribute → Horizontally</em>.</summary>
    public RelayCommand DistributeHorizontallyCommand { get; }

    /// <summary>Gets <em>Arrange → Distribute → Vertically</em>.</summary>
    public RelayCommand DistributeVerticallyCommand { get; }

    /// <summary>Gets <em>Arrange → Bring to Front</em>.</summary>
    public RelayCommand BringToFrontCommand { get; }

    /// <summary>Gets <em>Arrange → Send to Back</em>.</summary>
    public RelayCommand SendToBackCommand { get; }

    /// <summary>Gets <em>Arrange → Pin</em> / <em>Unpin</em>.</summary>
    public RelayCommand TogglePinCommand { get; }

    /// <summary>Gets <em>Arrange → Rotate 90° Clockwise</em>.</summary>
    public RelayCommand RotateClockwiseCommand { get; }

    /// <summary>Gets <em>Arrange → Rotate 90° Counter-clockwise</em>.</summary>
    public RelayCommand RotateCounterClockwiseCommand { get; }

    /// <summary>Gets <em>Arrange → Reset Rotation</em>.</summary>
    public RelayCommand ResetRotationCommand { get; }

    /// <summary>Gets the command that spreads the connector ends on each side of the selected shapes evenly along it.</summary>
    public RelayCommand DistributeConnectionPointsCommand { get; }

    /// <summary>Gets the command that gathers the connector ends on each side of the selected shapes at its middle.</summary>
    public RelayCommand RegroupConnectionPointsCommand { get; }

    /// <summary>Gets the command that gives the connector ends on the selected shapes back their automatic sides.</summary>
    public RelayCommand ResetConnectionPointsCommand { get; }

    /// <summary>
    /// Gets the pin entry's header: <c>Unpin</c> when every selected shape is pinned, else <c>Pin</c>.
    /// </summary>
    public string PinHeader { get; private set => SetProperty(ref field, value); } = "Pin";

    private DiagramEditor? Editor => _active.Current?.Editor;

    private RelayCommand Command(Action execute, int minimumShapes)
    {
        RelayCommand command = new(execute, () => Editor is { } editor && editor.SelectedShapes.Count >= minimumShapes);
        _commands.Add(command);

        return command;
    }

    // Enabled while a connector is attached to a selected shape.
    private RelayCommand ConnectionPointsCommand(ConnectionPointArrangement mode)
    {
        RelayCommand command = new(() => Editor?.ArrangeConnectionPoints(mode), () => Editor is { HasConnectionPoints: true });
        _commands.Add(command);

        return command;
    }

    private void Refresh()
    {
        _commands.ForEach(command => command.NotifyCanExecuteChanged());

        IReadOnlyList<Shape> selected = Editor?.SelectedShapes ?? [];
        PinHeader = selected.Count > 0 && selected.All(shape => shape.Pinned) ? "Unpin" : "Pin";
    }
}
