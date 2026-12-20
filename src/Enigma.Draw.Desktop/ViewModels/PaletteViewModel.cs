using System;
using System.Collections.Generic;
using System.Linq;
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
/// <param name="AddCommand">Adds it to the active document.</param>
public sealed record PaletteItemViewModel(ShapeTemplate Template, ICommand AddCommand)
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
/// One group of the shape palette.
/// </summary>
/// <param name="Name">Its heading.</param>
/// <param name="Items">Its entries.</param>
public sealed record PaletteCategoryViewModel(string Name, IReadOnlyList<PaletteItemViewModel> Items);

/// <summary>
/// The shape palette: a click adds the shape in the middle of the view, selected.
/// </summary>
public sealed class PaletteViewModel
{
    private readonly ActiveSession _active;
    private readonly List<RelayCommand> _commands = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="PaletteViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    public PaletteViewModel(ActiveSession active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));

        Categories =
        [
            Category("Standard", ShapeCategory.Standard),
            Category("Flowchart", ShapeCategory.Flowchart),
        ];

        _active.CurrentChanged += (_, _) => _commands.ForEach(command => command.NotifyCanExecuteChanged());
    }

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

    private PaletteCategoryViewModel Category(string name, ShapeCategory category)
        => new(name, [.. ShapeCatalog.ByCategory(category).Select(template =>
        {
            RelayCommand add = new(() => Add(template), () => _active.Current is not null);
            _commands.Add(add);

            return new PaletteItemViewModel(template, add);
        })]);
}
