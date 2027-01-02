using System;
using System.Collections.Generic;
using Avalonia.Automation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Draw.Desktop.Services;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The window around its page: the navigation bar, and which of its two pages is shown — the diagrams or the settings.
/// </summary>
/// <remarks>
/// <para>
/// The pages are not built by Enigma.Avalonia.Desktop's navigation service: it takes a page out of the window and builds
/// the next one, and the canvas has to stay where it is. The window shows one page and hides the other instead,
/// following <see cref="IsDiagramsPage"/> and <see cref="IsSettingsPage"/>.
/// </para>
/// <para>
/// The items are the library's own <see cref="NavigationItem"/> controls, which its bar is built for; they are created
/// here and never shown anywhere else.
/// </para>
/// </remarks>
public sealed class ShellViewModel : ObservableObject
{
    /// <summary>
    /// The diagrams page's name: its icon's tooltip and what a screen reader says.
    /// </summary>
    public const string DiagramsHeader = "Diagrams";

    /// <summary>
    /// The settings page's name: its icon's tooltip and what a screen reader says.
    /// </summary>
    public const string SettingsHeader = "Settings";

    private readonly ActiveSession _active;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShellViewModel"/> class, on the diagrams page.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    /// <param name="preferences">How the window is laid out around the page.</param>
    public ShellViewModel(ActiveSession active, ShellPreferences preferences)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
        DiagramsItem = Item(DiagramsHeader, PhosphorIcon.TreeStructure);
        SettingsItem = Item(SettingsHeader, PhosphorIcon.Gear);
        Items = [DiagramsItem];
        FooterItems = [SettingsItem];
        SelectedItem = DiagramsItem;

        ShowSettingsCommand = new RelayCommand(ShowSettings);
    }

    /// <summary>
    /// Gets how the window is laid out around the page.
    /// </summary>
    public ShellPreferences Preferences { get; }

    /// <summary>
    /// Gets the diagrams page's item, at the start of the navigation bar.
    /// </summary>
    public NavigationItem DiagramsItem { get; }

    /// <summary>
    /// Gets the settings page's item, at the end of the navigation bar.
    /// </summary>
    public NavigationItem SettingsItem { get; }

    /// <summary>
    /// Gets the items at the start of the navigation bar.
    /// </summary>
    public IReadOnlyList<NavigationItem> Items { get; }

    /// <summary>
    /// Gets the items at the end of the navigation bar.
    /// </summary>
    public IReadOnlyList<NavigationItem> FooterItems { get; }

    /// <summary>
    /// Gets or sets the item whose page is shown.
    /// </summary>
    /// <remarks>
    /// The bar clears its selection as it rebuilds its lists; a page is always shown, so a <see langword="null"/> — or an
    /// item that is not on the bar — is not a choice and is ignored.
    /// </remarks>
    public NavigationItem? SelectedItem
    {
        get;
        set
        {
            if ((value != DiagramsItem && value != SettingsItem) || value == field)
            {
                return;
            }

            // The text being typed belongs to the page that is left.
            _active.CommitPendingInput();

            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsDiagramsPage));
                OnPropertyChanged(nameof(IsSettingsPage));

                // No menu and no shortcut acts on the diagram behind the settings.
                _active.IsShown = IsDiagramsPage;
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the diagrams are shown.
    /// </summary>
    public bool IsDiagramsPage => SelectedItem == DiagramsItem;

    /// <summary>
    /// Gets a value indicating whether the settings page is shown.
    /// </summary>
    public bool IsSettingsPage => SelectedItem == SettingsItem;

    /// <summary>
    /// Gets the command that shows the settings page: <em>Settings → All Settings</em> (<c>Ctrl+,</c>).
    /// </summary>
    public RelayCommand ShowSettingsCommand { get; }

    /// <summary>
    /// Shows the diagrams.
    /// </summary>
    public void ShowDiagrams() => SelectedItem = DiagramsItem;

    /// <summary>
    /// Shows the settings page.
    /// </summary>
    public void ShowSettings() => SelectedItem = SettingsItem;

    private static NavigationItem Item(string header, PhosphorIcon icon)
    {
        NavigationItem item = new()
        {
            Header = header,
            IconData = PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry(),
        };

        // The bar shows the header as a tooltip, and leaves what a screen reader says to the application.
        AutomationProperties.SetName(item, header);

        return item;
    }
}
