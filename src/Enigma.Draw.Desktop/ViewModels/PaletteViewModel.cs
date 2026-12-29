using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// One entry of the shape palette.
/// </summary>
public sealed class PaletteItemViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PaletteItemViewModel"/> class.
    /// </summary>
    /// <param name="template">The catalog entry.</param>
    /// <param name="placeCommand">Arms its placement on the active document.</param>
    /// <param name="addHereCommand">Adds it where the last context menu was opened.</param>
    public PaletteItemViewModel(ShapeTemplate template, ICommand placeCommand, ICommand addHereCommand)
    {
        Template = template ?? throw new ArgumentNullException(nameof(template));
        PlaceCommand = placeCommand ?? throw new ArgumentNullException(nameof(placeCommand));
        AddHereCommand = addHereCommand ?? throw new ArgumentNullException(nameof(addHereCommand));
    }

    /// <summary>
    /// Gets the catalog entry.
    /// </summary>
    public ShapeTemplate Template { get; }

    /// <summary>
    /// Gets the command that arms its placement: the next click on the canvas adds it there. Run again
    /// while armed, it gives up.
    /// </summary>
    public ICommand PlaceCommand { get; }

    /// <summary>
    /// Gets the command that adds it where the last context menu was opened.
    /// </summary>
    public ICommand AddHereCommand { get; }

    /// <summary>
    /// Gets what the palette calls it.
    /// </summary>
    public string DisplayName => Template.DisplayName;

    /// <summary>
    /// Gets the shape its thumbnail draws.
    /// </summary>
    public Shape Prototype => Template.Prototype;

    /// <summary>
    /// Gets a value indicating whether it is the shape being placed.
    /// </summary>
    public bool IsPlacing { get; internal set => SetProperty(ref field, value); }
}

/// <summary>
/// The palette's <em>Icon…</em> button.
/// </summary>
public sealed class PaletteIconButtonViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PaletteIconButtonViewModel"/> class.
    /// </summary>
    /// <param name="command">Picks an icon and arms its placement.</param>
    public PaletteIconButtonViewModel(ICommand command)
        => Command = command ?? throw new ArgumentNullException(nameof(command));

    /// <summary>
    /// Gets the command that picks an icon and arms its placement.
    /// </summary>
    public ICommand Command { get; }

    /// <summary>
    /// Gets a value indicating whether an icon is being placed.
    /// </summary>
    public bool IsPlacing { get; internal set => SetProperty(ref field, value); }
}

/// <summary>
/// One group of the shape palette.
/// </summary>
/// <param name="Name">Its heading.</param>
/// <param name="Items">Its shapes.</param>
/// <param name="IconButton">The <em>Icon…</em> button ending the group, if it has one.</param>
public sealed record PaletteCategoryViewModel(string Name, IReadOnlyList<PaletteItemViewModel> Items, PaletteIconButtonViewModel? IconButton = null)
{
    /// <summary>
    /// Gets what the group shows, in order: its shapes, then its <em>Icon…</em> button.
    /// </summary>
    public IReadOnlyList<object> Entries { get; } = IconButton is null ? [.. Items] : [.. Items, IconButton];
}

/// <summary>
/// One connector kind in the palette.
/// </summary>
public sealed class ConnectorItemViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectorItemViewModel"/> class.
    /// </summary>
    /// <param name="template">The kind.</param>
    /// <param name="startCommand">Arms the drawing of a connector of this kind.</param>
    public ConnectorItemViewModel(ConnectorTemplate template, ICommand startCommand)
    {
        Template = template ?? throw new ArgumentNullException(nameof(template));
        StartCommand = startCommand ?? throw new ArgumentNullException(nameof(startCommand));
    }

    /// <summary>
    /// Gets the kind's entry.
    /// </summary>
    public ConnectorTemplate Template { get; }

    /// <summary>
    /// Gets the kind.
    /// </summary>
    public ConnectorKind Kind => Template.Kind;

    /// <summary>
    /// Gets what the kind is called.
    /// </summary>
    public string DisplayName => Template.DisplayName;

    /// <summary>
    /// Gets the command that arms the drawing of a connector of this kind: the next drag from one shape
    /// to another connects them. Run again while armed, it gives up.
    /// </summary>
    public ICommand StartCommand { get; }

    /// <summary>
    /// Gets a value indicating whether a connector of this kind is being drawn: its mode is armed.
    /// </summary>
    public bool IsActive { get; internal set => SetProperty(ref field, value); }
}

/// <summary>
/// A group of connector kinds in the palette.
/// </summary>
/// <param name="Name">The group's name.</param>
/// <param name="Items">Its kinds.</param>
public sealed record ConnectorGroupViewModel(string Name, IReadOnlyList<ConnectorItemViewModel> Items);

/// <summary>
/// The shape palette: a click arms the placement of a shape, which the next click on the canvas adds
/// where it lands.
/// </summary>
public sealed class PaletteViewModel : ObservableObject
{
    /// <summary>The side of an icon added from the palette.</summary>
    public const double IconSize = 64;

    private readonly ActiveSession _active;
    private readonly IIconPicker _iconPicker;
    private readonly List<RelayCommand> _commands = [];
    private DiagramSession? _observed;

    /// <summary>
    /// Initializes a new instance of the <see cref="PaletteViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    /// <param name="iconPicker">Asks for the icon of <see cref="PlaceIconCommand"/>.</param>
    public PaletteViewModel(ActiveSession active, IIconPicker iconPicker)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        _iconPicker = iconPicker ?? throw new ArgumentNullException(nameof(iconPicker));

        PlaceIconCommand = new AsyncRelayCommand(PlaceIconAsync, () => _active.Current is not null);
        IconButton = new PaletteIconButtonViewModel(PlaceIconCommand);
        Categories =
        [
            Category("Standard", ShapeCategory.Standard, IconButton),
            Category("Flowchart", ShapeCategory.Flowchart),
            Category("UML", ShapeCategory.Uml),
        ];

        SelectRoutingCommand = new RelayCommand<ConnectorRouting>(routing => SelectRouting(routing), _ => _active.Current is not null);
        ConnectorGroups =
        [
            ConnectorGroup("Standard", ConnectorFamily.Standard),
            ConnectorGroup("UML", ConnectorFamily.Uml),
        ];

        _active.CurrentChanged += (_, _) =>
        {
            _commands.ForEach(command => command.NotifyCanExecuteChanged());
            PlaceIconCommand.NotifyCanExecuteChanged();
            SelectRoutingCommand.NotifyCanExecuteChanged();
            Observe(_active.Current);
        };
        Observe(_active.Current);
    }

    /// <summary>
    /// Gets <em>Icon…</em>: picks an icon and arms its placement; while an icon is being placed, gives up instead.
    /// </summary>
    public AsyncRelayCommand PlaceIconCommand { get; }

    /// <summary>
    /// Gets the <em>Icon…</em> button ending the Standard group.
    /// </summary>
    public PaletteIconButtonViewModel IconButton { get; }

    /// <summary>
    /// Gets the connector kinds, standard then UML.
    /// </summary>
    public IReadOnlyList<ConnectorGroupViewModel> ConnectorGroups { get; }

    /// <summary>
    /// Gets the command that makes a routing the active one, and gives it to the selected connectors.
    /// </summary>
    public RelayCommand<ConnectorRouting> SelectRoutingCommand { get; }

    /// <summary>
    /// Gets a value indicating whether the next connector is drawn as a curve.
    /// </summary>
    public bool IsBezier { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether the next connector is drawn as a straight line.
    /// </summary>
    public bool IsStraight { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the groups, in palette order.
    /// </summary>
    public IReadOnlyList<PaletteCategoryViewModel> Categories { get; }

    /// <summary>
    /// Arms the placement of a palette entry on the active document: the next click on the canvas adds
    /// it there. A classifier then opens with its name being edited. Arming the entry already armed
    /// gives up instead.
    /// </summary>
    /// <param name="template">The entry.</param>
    /// <returns><see langword="false"/> without a document.</returns>
    public bool BeginPlacement(ShapeTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        if (_active.Current is not { } session)
        {
            return false;
        }

        session.Interaction.BeginPlacement(template.Prototype);

        return true;
    }

    /// <summary>
    /// Adds a palette entry to the active document, centred where the last context menu was opened
    /// (the middle of the view when none was).
    /// </summary>
    /// <param name="template">The entry.</param>
    /// <returns>The shape added, or <see langword="null"/> without a document.</returns>
    public Shape? AddHere(ShapeTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        return _active.Current is { } session
            ? NameNew(session, session.Editor.AddFromTemplate(template, session.Interaction.LastContextPoint ?? session.Viewport.VisibleWorld.Center))
            : null;
    }

    /// <summary>
    /// Arms the drawing of a connector of a kind on the active document: the next drag from one shape
    /// to another connects them. The kind is also the one a shape's connection handles draw from then
    /// on. Arming the kind already armed gives up instead. The selected connectors are left as they are.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns><see langword="false"/> without a document.</returns>
    public bool BeginConnector(ConnectorKind kind)
    {
        if (_active.Current is not { } session)
        {
            return false;
        }

        session.Interaction.BeginConnectorTool(kind);

        return true;
    }

    /// <summary>
    /// Makes a routing the one the next connector is drawn with, and gives it to the selected connectors.
    /// </summary>
    /// <param name="routing">The routing.</param>
    public void SelectRouting(ConnectorRouting routing)
    {
        if (_active.Current is not { } session)
        {
            return;
        }

        session.ActiveRouting = routing;

        if (session.Editor.SelectedConnectors.Count > 0)
        {
            session.Editor.SetConnectorRouting(routing);
        }
    }

    /// <summary>
    /// Picks an icon and arms its placement, 64 × 64, on the active document. While an icon is being
    /// placed, gives up instead, without asking.
    /// </summary>
    /// <returns><see langword="true"/> when a placement was armed.</returns>
    public async Task<bool> PlaceIconAsync()
    {
        if (_active.Current is not { } current)
        {
            return false;
        }

        if (current.Interaction.PlacementPrototype is IconShape)
        {
            current.Interaction.CancelTool();
            return false;
        }

        if (await _iconPicker.PickAsync(null) is not { } choice)
        {
            return false;
        }

        // The tab may have changed while the picker was open: place on the one active now.
        if (_active.Current is not { } session)
        {
            return false;
        }

        session.Interaction.BeginPlacement(new IconShape { Id = string.Empty, Icon = choice.Name, Weight = choice.Weight, Width = IconSize, Height = IconSize });

        return true;
    }

    // A new classifier opens with its name being typed.
    private static Shape NameNew(DiagramSession session, Shape shape)
    {
        if (shape is UmlClassifierShape)
        {
            session.Interaction.RequestTextEdit();
        }

        return shape;
    }

    private PaletteCategoryViewModel Category(string name, ShapeCategory category, PaletteIconButtonViewModel? iconButton = null)
        => new(
            name,
            [.. ShapeCatalog.ByCategory(category).Select(template =>
            {
                RelayCommand place = new(() => BeginPlacement(template), () => _active.Current is not null);
                RelayCommand addHere = new(() => AddHere(template), () => _active.Current is not null);
                _commands.Add(place);
                _commands.Add(addHere);

                return new PaletteItemViewModel(template, place, addHere);
            })],
            iconButton);

    private ConnectorGroupViewModel ConnectorGroup(string name, ConnectorFamily family)
        => new(
            name,
            [.. ConnectorCatalog.ByFamily(family).Select(template =>
            {
                RelayCommand start = new(() => BeginConnector(template.Kind), () => _active.Current is not null);
                _commands.Add(start);

                return new ConnectorItemViewModel(template, start);
            })]);

    // The active kind and routing, and the mode armed, belong to each document: follow the one shown.
    private void Observe(DiagramSession? session)
    {
        if (_observed is not null)
        {
            _observed.ActiveConnectorChanged -= OnActiveConnectorChanged;
            _observed.Interaction.ToolChanged -= OnToolChanged;
        }

        _observed = session;

        if (session is not null)
        {
            session.ActiveConnectorChanged += OnActiveConnectorChanged;
            session.Interaction.ToolChanged += OnToolChanged;
        }

        RefreshConnectors();
        RefreshPlacing();
    }

    private void OnActiveConnectorChanged(object? sender, EventArgs e) => RefreshConnectors();

    private void OnToolChanged(object? sender, EventArgs e)
    {
        RefreshPlacing();
        RefreshConnectors();
    }

    // Marks the entry being placed: a catalog entry by its prototype, the icon button for any icon.
    private void RefreshPlacing()
    {
        Shape? placing = _active.Current?.Interaction.PlacementPrototype;

        foreach (PaletteItemViewModel item in Categories.SelectMany(category => category.Items))
        {
            item.IsPlacing = placing is not null && ReferenceEquals(placing, item.Template.Prototype);
        }

        IconButton.IsPlacing = placing is IconShape;
    }

    private void RefreshConnectors()
    {
        DiagramSession? session = _active.Current;

        foreach (ConnectorItemViewModel item in ConnectorGroups.SelectMany(group => group.Items))
        {
            item.IsActive = session is not null && session.Interaction.ConnectorTool == item.Kind;
        }

        IsBezier = session is { ActiveRouting: ConnectorRouting.Bezier };
        IsStraight = session is { ActiveRouting: ConnectorRouting.Straight };
    }
}
