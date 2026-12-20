using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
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
/// The shape palette: a click adds the shape in the middle of the view, selected.
/// </summary>
public sealed class PaletteViewModel
{
    /// <summary>The side of an icon added from the palette.</summary>
    public const double IconSize = 64;

    private readonly ActiveSession _active;
    private readonly IIconPicker _iconPicker;
    private readonly List<RelayCommand> _commands = [];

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
        ];

        _active.CurrentChanged += (_, _) =>
        {
            _commands.ForEach(command => command.NotifyCanExecuteChanged());
            AddIconCommand.NotifyCanExecuteChanged();
        };
    }

    /// <summary>
    /// Gets <em>Icon…</em>: picks an icon and adds it in the middle of the view, selected.
    /// </summary>
    public AsyncRelayCommand AddIconCommand { get; }

    /// <summary>
    /// Gets the groups, in palette order.
    /// </summary>
    public IReadOnlyList<PaletteCategoryViewModel> Categories { get; }

    /// <summary>
    /// Adds a palette entry to the active document, in the middle of its view.
    /// </summary>
    /// <param name="template">The entry.</param>
    /// <returns>The shape added, or <see langword="null"/> without a document.</returns>
    public Shape? Add(ShapeTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        return _active.Current is { } session
            ? session.Editor.AddFromTemplate(template, session.Viewport.VisibleWorld.Center)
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
            ? session.Editor.AddFromTemplate(template, session.Interaction.LastContextPoint ?? session.Viewport.VisibleWorld.Center)
            : null;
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
}
