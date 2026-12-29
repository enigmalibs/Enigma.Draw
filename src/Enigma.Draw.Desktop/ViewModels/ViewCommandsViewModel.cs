using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Configuration;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The View menu: zoom, origin, the grid and the side panels — shown or hidden, and their widths.
/// </summary>
public sealed class ViewCommandsViewModel : ObservableObject
{
    private readonly ActiveSession _active;
    private readonly IConfig<AppSettings> _settings;
    private readonly ISettingsWriter _writer;

    /// <summary>
    /// Initializes a new instance of the <see cref="ViewCommandsViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    /// <param name="settings">Where the grid setting lives.</param>
    /// <param name="writer">Saves the settings.</param>
    public ViewCommandsViewModel(ActiveSession active, IConfig<AppSettings> settings, ISettingsWriter writer)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));

        ZoomInCommand = new RelayCommand(() => Viewport?.ZoomIn(), HasSession);
        ZoomOutCommand = new RelayCommand(() => Viewport?.ZoomOut(), HasSession);
        ResetZoomCommand = new RelayCommand(() => Viewport?.ResetZoom(), HasSession);
        ZoomToFitCommand = new RelayCommand(ZoomToFit, HasSession);
        GoToOriginCommand = new RelayCommand(() => Viewport?.GoToOrigin(), HasSession);
        ToggleGridCommand = new AsyncRelayCommand(() => SetShowGridAsync(!ShowGrid), AsyncRelayCommandOptions.AllowConcurrentExecutions);
        TogglePaletteCommand = new AsyncRelayCommand(() => SetShowPaletteAsync(!ShowPalette), AsyncRelayCommandOptions.AllowConcurrentExecutions);
        ToggleInspectorCommand = new AsyncRelayCommand(() => SetShowInspectorAsync(!ShowInspector), AsyncRelayCommandOptions.AllowConcurrentExecutions);
        SavePanelWidthsCommand = new AsyncRelayCommand(SavePanelWidthsAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);

        _active.CurrentChanged += (_, _) => RefreshCommands();
    }

    /// <summary>Gets <em>View → Zoom In</em>.</summary>
    public RelayCommand ZoomInCommand { get; }

    /// <summary>Gets <em>View → Zoom Out</em>.</summary>
    public RelayCommand ZoomOutCommand { get; }

    /// <summary>Gets <em>View → Reset Zoom</em>.</summary>
    public RelayCommand ResetZoomCommand { get; }

    /// <summary>Gets <em>View → Zoom to Fit</em>.</summary>
    public RelayCommand ZoomToFitCommand { get; }

    /// <summary>Gets <em>View → Go to Origin</em>.</summary>
    public RelayCommand GoToOriginCommand { get; }

    /// <summary>Gets <em>View → Show Grid</em>.</summary>
    public AsyncRelayCommand ToggleGridCommand { get; }

    /// <summary>Gets <em>View → Shapes Panel</em>.</summary>
    public AsyncRelayCommand TogglePaletteCommand { get; }

    /// <summary>
    /// Gets a value indicating whether the canvas shows its dot grid.
    /// </summary>
    public bool ShowGrid => _settings.Value.ShowGrid;

    /// <summary>
    /// Gets a value indicating whether the shape palette is shown.
    /// </summary>
    public bool ShowPalette => _settings.Value.ShowPalette;

    /// <summary>Gets <em>View → Inspector Panel</em>.</summary>
    public AsyncRelayCommand ToggleInspectorCommand { get; }

    /// <summary>
    /// Gets a value indicating whether the inspector panel is shown.
    /// </summary>
    public bool ShowInspector => _settings.Value.ShowInspector;

    /// <summary>
    /// Gets or sets the width of the shape palette, in pixels, clamped to
    /// [<see cref="AppSettings.MinPaletteWidth"/>, <see cref="AppSettings.MaxPaletteWidth"/>]. Setting it
    /// does not save it: <see cref="SavePanelWidthsCommand"/> does, once a drag ends.
    /// </summary>
    public double PaletteWidth
    {
        get => Clamp(_settings.Value.PaletteWidth, AppSettings.MinPaletteWidth, AppSettings.MaxPaletteWidth, AppSettings.DefaultPaletteWidth);
        set
        {
            double width = Clamp(value, AppSettings.MinPaletteWidth, AppSettings.MaxPaletteWidth, PaletteWidth);

            if (_settings.Value.PaletteWidth != width)
            {
                _settings.Value.PaletteWidth = width;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the width of the inspector panel, in pixels, clamped to
    /// [<see cref="AppSettings.MinInspectorWidth"/>, <see cref="AppSettings.MaxInspectorWidth"/>]. Setting it
    /// does not save it: <see cref="SavePanelWidthsCommand"/> does, once a drag ends.
    /// </summary>
    public double InspectorWidth
    {
        get => Clamp(_settings.Value.InspectorWidth, AppSettings.MinInspectorWidth, AppSettings.MaxInspectorWidth, AppSettings.DefaultInspectorWidth);
        set
        {
            double width = Clamp(value, AppSettings.MinInspectorWidth, AppSettings.MaxInspectorWidth, InspectorWidth);

            if (_settings.Value.InspectorWidth != width)
            {
                _settings.Value.InspectorWidth = width;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Gets the command that saves the panel widths, run when a panel border is let go.</summary>
    public AsyncRelayCommand SavePanelWidthsCommand { get; }

    private Viewport? Viewport => _active.Current?.Viewport;

    /// <summary>
    /// Saves the panel widths as they are now.
    /// </summary>
    /// <returns>A task that completes once the settings are saved.</returns>
    public async Task SavePanelWidthsAsync() => await _writer.SaveAsync();

    /// <summary>
    /// Shows or hides the grid and saves the setting.
    /// </summary>
    /// <param name="show">Whether to show it.</param>
    /// <returns>A task that completes once the setting is saved.</returns>
    public async Task SetShowGridAsync(bool show)
    {
        if (_settings.Value.ShowGrid == show)
        {
            return;
        }

        _settings.Value.ShowGrid = show;
        OnPropertyChanged(nameof(ShowGrid));
        await _writer.SaveAsync();
    }

    /// <summary>
    /// Shows or hides the shape palette and saves the setting.
    /// </summary>
    /// <param name="show">Whether to show it.</param>
    /// <returns>A task that completes once the setting is saved.</returns>
    public async Task SetShowPaletteAsync(bool show)
    {
        if (_settings.Value.ShowPalette == show)
        {
            return;
        }

        _settings.Value.ShowPalette = show;
        OnPropertyChanged(nameof(ShowPalette));
        await _writer.SaveAsync();
    }

    /// <summary>
    /// Shows or hides the inspector panel and saves the setting.
    /// </summary>
    /// <param name="show">Whether to show it.</param>
    /// <returns>A task that completes once the setting is saved.</returns>
    public async Task SetShowInspectorAsync(bool show)
    {
        if (_settings.Value.ShowInspector == show)
        {
            return;
        }

        _settings.Value.ShowInspector = show;
        OnPropertyChanged(nameof(ShowInspector));
        await _writer.SaveAsync();
    }

    /// <summary>
    /// Fits the active document in its viewport; an empty document goes to the origin at 100 %.
    /// </summary>
    public void ZoomToFit()
    {
        if (_active.Current is not { } session)
        {
            return;
        }

        if (DiagramBounds.Of(session.Editor.Document) is { } content)
        {
            session.Viewport.ZoomToFit(content);
        }
        else
        {
            session.Viewport.ResetZoom();
            session.Viewport.GoToOrigin();
        }
    }

    private bool HasSession() => _active.Current is not null;

    // A width in its range; a value that is not a number falls back.
    private static double Clamp(double value, double min, double max, double fallback)
        => double.IsFinite(value) ? Math.Clamp(Math.Round(value), min, max) : fallback;

    private void RefreshCommands()
    {
        ZoomInCommand.NotifyCanExecuteChanged();
        ZoomOutCommand.NotifyCanExecuteChanged();
        ResetZoomCommand.NotifyCanExecuteChanged();
        ZoomToFitCommand.NotifyCanExecuteChanged();
        GoToOriginCommand.NotifyCanExecuteChanged();
    }
}
