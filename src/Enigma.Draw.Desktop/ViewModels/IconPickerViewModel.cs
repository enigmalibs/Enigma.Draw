using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Services;
using Enigma.Icons.Phosphor;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// One icon of the picker.
/// </summary>
/// <param name="Kind">The icon.</param>
/// <param name="Name">Its kebab-case name.</param>
public sealed record IconEntry(PhosphorIcon Kind, string Name);

/// <summary>
/// The icon picker: a search over the icon set's names and a weight.
/// </summary>
public sealed class IconPickerViewModel : ObservableObject
{
    /// <summary>The most icons shown at once.</summary>
    public const int MaxResults = 300;

    private static readonly IReadOnlyList<IconEntry> AllEntries = [.. PhosphorIconNames.All
        .Select(name => PhosphorIconNames.TryParse(name, out PhosphorIcon kind) ? new IconEntry(kind, name) : null)
        .OfType<IconEntry>()];

    /// <summary>
    /// Initializes a new instance of the <see cref="IconPickerViewModel"/> class.
    /// </summary>
    public IconPickerViewModel() => Refresh();

    /// <summary>
    /// Gets the number of icons in the set.
    /// </summary>
    public static int TotalCount => AllEntries.Count;

    /// <summary>
    /// Gets or sets the search: a part of the name, case ignored; a space matches a hyphen.
    /// </summary>
    public string Search
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                Refresh();
            }
        }
    } = string.Empty;

    /// <summary>
    /// Gets or sets the weight the icons are shown and picked in.
    /// </summary>
    public PhosphorWeight Weight { get; set => SetProperty(ref field, value); } = PhosphorWeight.Regular;

    /// <summary>
    /// Gets the weights to choose from.
    /// </summary>
    public IReadOnlyList<PhosphorWeight> Weights { get; } = Enum.GetValues<PhosphorWeight>();

    /// <summary>
    /// Gets the icons matching the search, at most <see cref="MaxResults"/>.
    /// </summary>
    public ObservableCollection<IconEntry> Results { get; } = [];

    /// <summary>
    /// Gets or sets the icon selected.
    /// </summary>
    public IconEntry? Selected { get; set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a line on how many icons match.
    /// </summary>
    public string ResultSummary { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets the icon and weight picked, or <see langword="null"/> when none is selected.
    /// </summary>
    public IconChoice? Choice => Selected is { } selected ? new IconChoice(selected.Name, ToIconWeight(Weight)) : null;

    /// <summary>
    /// Maps the icon set's weight to the model's.
    /// </summary>
    /// <param name="weight">The icon set's weight.</param>
    /// <returns>The model's.</returns>
    public static IconWeight ToIconWeight(PhosphorWeight weight) => weight switch
    {
        PhosphorWeight.Thin => IconWeight.Thin,
        PhosphorWeight.Light => IconWeight.Light,
        PhosphorWeight.Bold => IconWeight.Bold,
        PhosphorWeight.Fill => IconWeight.Fill,
        PhosphorWeight.Duotone => IconWeight.Duotone,
        _ => IconWeight.Regular,
    };

    /// <summary>
    /// Maps the model's weight to the icon set's.
    /// </summary>
    /// <param name="weight">The model's weight.</param>
    /// <returns>The icon set's.</returns>
    public static PhosphorWeight ToPhosphorWeight(IconWeight weight) => weight switch
    {
        IconWeight.Thin => PhosphorWeight.Thin,
        IconWeight.Light => PhosphorWeight.Light,
        IconWeight.Bold => PhosphorWeight.Bold,
        IconWeight.Fill => PhosphorWeight.Fill,
        IconWeight.Duotone => PhosphorWeight.Duotone,
        _ => PhosphorWeight.Regular,
    };

    /// <summary>
    /// Starts from an icon: its weight, and its entry selected when it is shown.
    /// </summary>
    /// <param name="current">The icon, or <see langword="null"/>.</param>
    public void Preselect(IconChoice? current)
    {
        if (current is null)
        {
            return;
        }

        Weight = ToPhosphorWeight(current.Weight);
        Selected = Results.FirstOrDefault(entry => entry.Name == current.Name);
    }

    private void Refresh()
    {
        string needle = Search.Trim().Replace(' ', '-');
        List<IconEntry> matches = needle.Length == 0
            ? [.. AllEntries]
            : [.. AllEntries.Where(entry => entry.Name.Contains(needle, StringComparison.OrdinalIgnoreCase))];

        Results.Clear();

        foreach (IconEntry entry in matches.Take(MaxResults))
        {
            Results.Add(entry);
        }

        if (Selected is { } selected && !Results.Contains(selected))
        {
            Selected = null;
        }

        ResultSummary = matches.Count switch
        {
            0 => "No icon matches the search",
            1 => "1 icon",
            > MaxResults => string.Create(CultureInfo.InvariantCulture, $"Showing {MaxResults:N0} of {matches.Count:N0} — refine the search"),
            _ => string.Create(CultureInfo.InvariantCulture, $"{matches.Count:N0} icons"),
        };
    }
}
