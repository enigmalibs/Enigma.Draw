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
/// <param name="Template">The catalog entry.</param>
/// <param name="AddCommand">Adds it to the active document, in the middle of the view.</param>
/// <param name="AddHereCommand">Adds it where the last context menu was opened.</param>
public sealed record PaletteItemViewModel(ShapeTemplate Template, ICommand AddCommand, ICommand AddHereCommand)
{
    /// <summary>
    /// Gets what the palette calls it.
    /// </summary>
    public string DisplayName => Template.DisplayName;

    /// <summary>
    /// Gets the shape its thumbnail draws.
    /// </summary>
    public Shape Prototype => Template.Prototype;
}

/// <summary>
/// The palette's <em>Icon…</em> button.
/// </summary>
/// <param name="Command">Picks an icon and adds it.</param>
public sealed record PaletteIconButtonViewModel(ICommand Command);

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
    /// <param name="selectCommand">Makes it the active kind.</param>
    public ConnectorItemViewModel(ConnectorTemplate template, ICommand selectCommand)
    {
        Template = template ?? throw new ArgumentNullException(nameof(template));
        SelectCommand = selectCommand ?? throw new ArgumentNullException(nameof(selectCommand));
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
    /// Gets the command that makes it the active kind, and gives it to the selected connectors.
    /// </summary>
    public ICommand SelectCommand { get; }

    /// <summary>
    /// Gets a value indicating whether it is the kind the next connector is drawn with.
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
/// The shape palette: a click adds the shape in the middle of the view, selected.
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
    /// <param name="iconPicker">Asks for the icon of <see cref="AddIconCommand"/>.</param>
    public PaletteViewModel(ActiveSession active, IIconPicker iconPicker)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        _iconPicker = iconPicker ?? throw new ArgumentNullException(nameof(iconPicker));

        AddIconCommand = new AsyncRelayCommand(AddIconAsync, () => _active.Current is not null);
        Categories =
        [
            Category("Standard", ShapeCategory.Standard, new PaletteIconButtonViewModel(AddIconCommand)),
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
            AddIconCommand.NotifyCanExecuteChanged();
            SelectRoutingCommand.NotifyCanExecuteChanged();
            Observe(_active.Current);
        };
        Observe(_active.Current);
    }

    /// <summary>
    /// Gets <em>Icon…</em>: picks an icon and adds it in the middle of the view, selected.
    /// </summary>
    public AsyncRelayCommand AddIconCommand { get; }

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
    /// Adds a palette entry to the active document, in the middle of its view. A classifier opens with
    /// its name being edited.
    /// </summary>
    /// <param name="template">The entry.</param>
    /// <returns>The shape added, or <see langword="null"/> without a document.</returns>
    public Shape? Add(ShapeTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        return _active.Current is { } session
            ? NameNew(session, session.Editor.AddFromTemplate(template, session.Viewport.VisibleWorld.Center))
            : null;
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
    /// Makes a kind the one the next connector is drawn with, and gives it to the selected connectors.
    /// </summary>
    /// <param name="kind">The kind.</param>
    public void SelectConnectorKind(ConnectorKind kind)
    {
        if (_active.Current is not { } session)
        {
            return;
        }

        session.ActiveConnectorKind = kind;

        if (session.Editor.SelectedConnectors.Count > 0)
        {
            session.Editor.SetConnectorKind(kind);
        }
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
    /// Picks an icon and adds it, 64 × 64, in the middle of the active document's view.
    /// </summary>
    /// <returns>The shape added, or <see langword="null"/> when cancelled or without a document.</returns>
    public async Task<Shape?> AddIconAsync()
    {
        if (_active.Current is null || await _iconPicker.PickAsync(null) is not { } choice)
        {
            return null;
        }

        // The tab may have changed while the picker was open: add to the one active now.
        return _active.Current is { } session
            ? session.Editor.AddCentred(
                new IconShape { Id = string.Empty, Icon = choice.Name, Weight = choice.Weight, Width = IconSize, Height = IconSize },
                session.Viewport.VisibleWorld.Center)
            : null;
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
                RelayCommand add = new(() => Add(template), () => _active.Current is not null);
                RelayCommand addHere = new(() => AddHere(template), () => _active.Current is not null);
                _commands.Add(add);
                _commands.Add(addHere);

                return new PaletteItemViewModel(template, add, addHere);
            })],
            iconButton);

    private ConnectorGroupViewModel ConnectorGroup(string name, ConnectorFamily family)
        => new(
            name,
            [.. ConnectorCatalog.ByFamily(family).Select(template =>
            {
                RelayCommand select = new(() => SelectConnectorKind(template.Kind), () => _active.Current is not null);
                _commands.Add(select);

                return new ConnectorItemViewModel(template, select);
            })]);

    // The active kind and routing belong to each document: follow the one shown.
    private void Observe(DiagramSession? session)
    {
        if (_observed is not null)
        {
            _observed.ActiveConnectorChanged -= OnActiveConnectorChanged;
        }

        _observed = session;

        if (session is not null)
        {
            session.ActiveConnectorChanged += OnActiveConnectorChanged;
        }

        RefreshConnectors();
    }

    private void OnActiveConnectorChanged(object? sender, EventArgs e) => RefreshConnectors();

    private void RefreshConnectors()
    {
        DiagramSession? session = _active.Current;

        foreach (ConnectorItemViewModel item in ConnectorGroups.SelectMany(group => group.Items))
        {
            item.IsActive = session is not null && session.ActiveConnectorKind == item.Kind;
        }

        IsBezier = session is { ActiveRouting: ConnectorRouting.Bezier };
        IsStraight = session is { ActiveRouting: ConnectorRouting.Straight };
    }
}
