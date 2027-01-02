using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Extensions;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The settings page: every setting of the application, grouped by what it acts on.
/// </summary>
/// <remarks>
/// It changes nothing itself. Every change goes through <see cref="SettingsMenuViewModel"/>,
/// <see cref="ViewCommandsViewModel"/> or <see cref="ShellPreferences"/>, which apply and write it, so the menus and the
/// page are two views of the same settings. A setter does not await the write: a binding has nowhere to return it to, and the change is applied before the
/// write begins.
/// </remarks>
public sealed class SettingsPageViewModel : ObservableObject
{
    private readonly SettingsMenuViewModel _menu;
    private readonly ViewCommandsViewModel _view;
    private readonly ShellPreferences _shell;
    private readonly IErrorReporter _errors;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPageViewModel"/> class.
    /// </summary>
    /// <param name="menu">The Settings menu, which applies and writes its settings.</param>
    /// <param name="view">The View menu, which applies and writes the grid's and the panels'.</param>
    /// <param name="shell">The window's layout, which applies and writes its settings.</param>
    /// <param name="errors">Told about a change that fails.</param>
    public SettingsPageViewModel(SettingsMenuViewModel menu, ViewCommandsViewModel view, ShellPreferences shell, IErrorReporter errors)
    {
        _menu = menu ?? throw new ArgumentNullException(nameof(menu));
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _shell = shell ?? throw new ArgumentNullException(nameof(shell));
        _errors = errors ?? throw new ArgumentNullException(nameof(errors));

        // A setting has the same name here as there, so a change made in a menu is announced as it is. All three live as
        // long as this does.
        _menu.PropertyChanged += OnSettingChanged;
        _view.PropertyChanged += OnSettingChanged;
        _shell.PropertyChanged += OnSettingChanged;
    }

    /// <summary>
    /// Gets the themes to choose between.
    /// </summary>
    public IReadOnlyList<AppTheme> Themes { get; } = [AppTheme.System, AppTheme.Light, AppTheme.Dark];

    /// <summary>
    /// Gets or sets the theme.
    /// </summary>
    public AppTheme Theme
    {
        get => _menu.Theme;
        set => Change(value, Theme, _menu.SetThemeAsync);
    }

    /// <summary>
    /// Gets the places of the menu bar to choose between.
    /// </summary>
    public IReadOnlyList<MenuBarPlacement> MenuBarPlacements { get; } = [MenuBarPlacement.BelowTitleBar, MenuBarPlacement.InTitleBar];

    /// <summary>
    /// Gets or sets where the menu bar is shown.
    /// </summary>
    public MenuBarPlacement MenuBarPlacement
    {
        get => _shell.MenuBarPlacement;
        set => Change(value, MenuBarPlacement, _shell.SetMenuBarPlacementAsync);
    }

    /// <summary>
    /// Gets the sides of the navigation bar to choose between.
    /// </summary>
    public IReadOnlyList<NavigationBarSide> NavigationBarSides { get; }
        = [NavigationBarSide.Left, NavigationBarSide.Right, NavigationBarSide.Top, NavigationBarSide.Bottom];

    /// <summary>
    /// Gets or sets the side of the page the navigation bar is on.
    /// </summary>
    public NavigationBarSide NavigationBarSide
    {
        get => _shell.NavigationBarSide;
        set => Change(value, NavigationBarSide, _shell.SetNavigationBarSideAsync);
    }

    /// <summary>
    /// Gets the ways of drawing the navigation bar's entries to choose between.
    /// </summary>
    public IReadOnlyList<NavigationBarDisplay> NavigationBarDisplays { get; }
        = [NavigationBarDisplay.SmallIcon, NavigationBarDisplay.SmallIconAndTitle, NavigationBarDisplay.LargeIcon, NavigationBarDisplay.LargeIconAndTitle];

    /// <summary>
    /// Gets or sets how the navigation bar draws its entries.
    /// </summary>
    public NavigationBarDisplay NavigationBarDisplay
    {
        get => _shell.NavigationBarDisplay;
        set => Change(value, NavigationBarDisplay, _shell.SetNavigationBarDisplayAsync);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the title is written in the title bar.
    /// </summary>
    public bool ShowWindowTitle
    {
        get => _shell.ShowWindowTitle;
        set => Change(value, ShowWindowTitle, _shell.SetShowWindowTitleAsync);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the status bar is shown.
    /// </summary>
    public bool ShowStatusBar
    {
        get => _shell.ShowStatusBar;
        set => Change(value, ShowStatusBar, _shell.SetShowStatusBarAsync);
    }

    /// <summary>
    /// Gets a value indicating whether the corners' radius is offered: where the application draws the window's frame,
    /// which is on Linux. Elsewhere the corners are the system's.
    /// </summary>
    public bool OffersCornerRadius { get; } = OperatingSystem.IsLinux();

    /// <summary>
    /// Gets the radii of the window's corners to choose between: every one the settings allow, so any of them is shown.
    /// </summary>
    public IReadOnlyList<int> WindowCornerRadii { get; }
        = [.. Enumerable.Range(AppSettings.MinWindowCornerRadius, AppSettings.MaxWindowCornerRadius - AppSettings.MinWindowCornerRadius + 1)];

    /// <summary>
    /// Gets or sets the radius of the window's corners.
    /// </summary>
    public int WindowCornerRadius
    {
        get => _shell.WindowCornerRadius;
        set => Change(value, WindowCornerRadius, _shell.SetWindowCornerRadiusAsync);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the canvas shows its dot grid.
    /// </summary>
    public bool ShowGrid
    {
        get => _view.ShowGrid;
        set => Change(value, ShowGrid, _view.SetShowGridAsync);
    }

    /// <summary>
    /// Gets or sets a value indicating whether connection handles appear around the shape under the pointer.
    /// </summary>
    public bool ShowConnectionHandles
    {
        get => _menu.ShowConnectionHandles;
        set => Change(value, ShowConnectionHandles, _menu.SetShowConnectionHandlesAsync);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the shape palette is shown.
    /// </summary>
    public bool ShowPalette
    {
        get => _view.ShowPalette;
        set => Change(value, ShowPalette, _view.SetShowPaletteAsync);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the inspector panel is shown.
    /// </summary>
    public bool ShowInspector
    {
        get => _view.ShowInspector;
        set => Change(value, ShowInspector, _view.SetShowInspectorAsync);
    }

    /// <summary>
    /// Gets the scales of a PNG export to choose between.
    /// </summary>
    public IReadOnlyList<int> ExportScales { get; } = [1, 2, 3, 4];

    /// <summary>
    /// Gets or sets how many pixels a PNG export has per diagram unit.
    /// </summary>
    public int ExportScale
    {
        get => _menu.ExportScale;
        set => Change(value, ExportScale, _menu.SetExportScaleAsync);
    }

    /// <summary>
    /// Gets the backgrounds of an export to choose between.
    /// </summary>
    public IReadOnlyList<ExportBackground> ExportBackgrounds { get; } = [ExportBackground.Solid, ExportBackground.Transparent];

    /// <summary>
    /// Gets or sets what an export shows behind the diagram.
    /// </summary>
    public ExportBackground ExportBackground
    {
        get => _menu.ExportBackground;
        set => Change(value, ExportBackground, _menu.SetExportBackgroundAsync);
    }

    /// <summary>
    /// Gets the colours of an export to choose between.
    /// </summary>
    public IReadOnlyList<ExportTheme> ExportThemes { get; } = [ExportTheme.SameAsApp, ExportTheme.Light, ExportTheme.Dark];

    /// <summary>
    /// Gets or sets the colours an export is drawn in.
    /// </summary>
    public ExportTheme ExportTheme
    {
        get => _menu.ExportTheme;
        set => Change(value, ExportTheme, _menu.SetExportThemeAsync);
    }

    private void OnSettingChanged(object? sender, PropertyChangedEventArgs e) => OnPropertyChanged(e);

    // A control writes back what it was just told: that is no change.
    private void Change<T>(T value, T current, Func<T, Task> set)
    {
        if (!EqualityComparer<T>.Default.Equals(value, current))
        {
            set(value).Forget(_errors);
        }
    }
}
