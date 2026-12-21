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
/// The View menu: zoom, origin and the grid.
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

    private Viewport? Viewport => _active.Current?.Viewport;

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

    private void RefreshCommands()
    {
        ZoomInCommand.NotifyCanExecuteChanged();
        ZoomOutCommand.NotifyCanExecuteChanged();
        ResetZoomCommand.NotifyCanExecuteChanged();
        ZoomToFitCommand.NotifyCanExecuteChanged();
        GoToOriginCommand.NotifyCanExecuteChanged();
    }
}
