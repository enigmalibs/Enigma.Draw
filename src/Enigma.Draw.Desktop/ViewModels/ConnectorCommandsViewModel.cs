using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The commands of the connector menu: they act on the selected connectors of the active document.
/// </summary>
public sealed class ConnectorCommandsViewModel
{
    private readonly ActiveSession _active;
    private readonly List<RelayCommand> _commands = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectorCommandsViewModel"/> class.
    /// </summary>
    /// <param name="active">The active document.</param>
    public ConnectorCommandsViewModel(ActiveSession active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));

        KindChoices = [.. ConnectorCatalog.All.Select(template => new MenuChoice(
            template.DisplayName,
            "connectorKind",
            () => AllSelected(connector => connector.Kind == template.Kind),
            Command(() => Editor?.SetConnectorKind(template.Kind))))];
        RoutingChoices =
        [
            new MenuChoice("_Bezier", "connectorRouting", () => AllSelected(connector => connector.Routing == ConnectorRouting.Bezier), Command(() => Editor?.SetConnectorRouting(ConnectorRouting.Bezier))),
            new MenuChoice("_Straight", "connectorRouting", () => AllSelected(connector => connector.Routing == ConnectorRouting.Straight), Command(() => Editor?.SetConnectorRouting(ConnectorRouting.Straight))),
        ];
        ReverseCommand = Command(() => Editor?.ReverseConnectors());
        EditLabelCommand = new RelayCommand(
            () => _active.Current?.Interaction.RequestTextEdit(),
            () => Editor is { Selection.Count: 1 } editor && editor.SelectedConnectors.Count == 1);
        _commands.Add(EditLabelCommand);

        _active.StateChanged += (_, _) => Refresh();
    }

    /// <summary>
    /// Gets the twelve kinds, standard then UML; the one every selected connector has is marked.
    /// </summary>
    public IReadOnlyList<MenuChoice> KindChoices { get; }

    /// <summary>
    /// Gets the two routings; the one every selected connector has is marked.
    /// </summary>
    public IReadOnlyList<MenuChoice> RoutingChoices { get; }

    /// <summary>
    /// Gets the command that turns the selected connectors round.
    /// </summary>
    public RelayCommand ReverseCommand { get; }

    /// <summary>
    /// Gets the command that edits the selected connector's middle label in place.
    /// </summary>
    public RelayCommand EditLabelCommand { get; }

    private DiagramEditor? Editor => _active.Current?.Editor;

    private bool AllSelected(Func<Connector, bool> predicate)
        => Editor?.SelectedConnectors is { Count: > 0 } connectors && connectors.All(predicate);

    private RelayCommand Command(Action execute)
    {
        RelayCommand command = new(execute, () => Editor?.SelectedConnectors.Count > 0);
        _commands.Add(command);

        return command;
    }

    private void Refresh()
    {
        _commands.ForEach(command => command.NotifyCanExecuteChanged());
        MenuChoice.Refresh(KindChoices);
        MenuChoice.Refresh(RoutingChoices);
    }
}
