using System;
using System.Collections.Generic;
using System.ComponentModel;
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
/// It changes nothing itself. Every change goes through <see cref="SettingsMenuViewModel"/> or
/// <see cref="ViewCommandsViewModel"/>, which apply and write it, so the menus and the page are two views of the same
/// settings. A setter does not await the write: a binding has nowhere to return it to, and the change is applied before the
/// write begins.
/// </remarks>
public sealed class SettingsPageViewModel : ObservableObject
{
    private readonly SettingsMenuViewModel _menu;
    private readonly ViewCommandsViewModel _view;
    private readonly IErrorReporter _errors;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPageViewModel"/> class.
    /// </summary>
    /// <param name="menu">The Settings menu, which applies and writes its settings.</param>
    /// <param name="view">The View menu, which applies and writes the grid's and the panels'.</param>
    /// <param name="errors">Told about a change that fails.</param>
    public SettingsPageViewModel(SettingsMenuViewModel menu, ViewCommandsViewModel view, IErrorReporter errors)
    {
        _menu = menu ?? throw new ArgumentNullException(nameof(menu));
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _errors = errors ?? throw new ArgumentNullException(nameof(errors));

        // A setting has the same name here as there, so a change made in a menu is announced as it is. Both live as long as
        // this does.
        _menu.PropertyChanged += OnSettingChanged;
        _view.PropertyChanged += OnSettingChanged;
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
