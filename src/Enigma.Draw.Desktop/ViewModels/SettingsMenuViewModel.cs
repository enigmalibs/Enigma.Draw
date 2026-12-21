using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Configuration;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The Settings menu: every preference is a toggle or a short choice, applied at once and written at
/// once.
/// </summary>
public sealed class SettingsMenuViewModel : ObservableObject
{
    private readonly IConfig<AppSettings> _settings;
    private readonly ISettingsWriter _writer;
    private readonly IThemeService _theme;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsMenuViewModel"/> class.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="writer">Writes them after each change.</param>
    /// <param name="theme">Applies the theme.</param>
    public SettingsMenuViewModel(IConfig<AppSettings> settings, ISettingsWriter writer, IThemeService theme)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        _theme = theme ?? throw new ArgumentNullException(nameof(theme));

        ThemeChoices =
        [
            new MenuChoice("_System", "theme", () => Value.Theme == AppTheme.System, Command(() => SetThemeAsync(AppTheme.System))),
            new MenuChoice("_Dark", "theme", () => Value.Theme == AppTheme.Dark, Command(() => SetThemeAsync(AppTheme.Dark))),
            new MenuChoice("_Light", "theme", () => Value.Theme == AppTheme.Light, Command(() => SetThemeAsync(AppTheme.Light))),
        ];

        ExportScaleChoices =
        [
            .. Enumerable.Range(1, 4).Select(scale => new MenuChoice(
                string.Create(CultureInfo.InvariantCulture, $"_{scale}×"),
                "exportScale",
                () => Value.ExportScale == scale,
                Command(() => SaveAsync(() => Value.ExportScale = scale)))),
        ];
        ExportBackgroundChoices =
        [
            new MenuChoice("_Solid", "exportBackground", () => Value.ExportBackground == ExportBackground.Solid, Command(() => SaveAsync(() => Value.ExportBackground = ExportBackground.Solid))),
            new MenuChoice("_Transparent", "exportBackground", () => Value.ExportBackground == ExportBackground.Transparent, Command(() => SaveAsync(() => Value.ExportBackground = ExportBackground.Transparent))),
        ];
        ExportThemeChoices =
        [
            new MenuChoice("_Same as App", "exportTheme", () => Value.ExportTheme == ExportTheme.SameAsApp, Command(() => SaveAsync(() => Value.ExportTheme = ExportTheme.SameAsApp))),
            new MenuChoice("_Light", "exportTheme", () => Value.ExportTheme == ExportTheme.Light, Command(() => SaveAsync(() => Value.ExportTheme = ExportTheme.Light))),
            new MenuChoice("_Dark", "exportTheme", () => Value.ExportTheme == ExportTheme.Dark, Command(() => SaveAsync(() => Value.ExportTheme = ExportTheme.Dark))),
        ];
        ToggleConnectionHandlesCommand = Command(() => SetShowConnectionHandlesAsync(!ShowConnectionHandles));
    }

    /// <summary>
    /// Gets <em>Settings → Export → PNG Scale</em>: 1× to 4×; the one set is marked.
    /// </summary>
    public IReadOnlyList<MenuChoice> ExportScaleChoices { get; }

    /// <summary>
    /// Gets <em>Settings → Export → Background</em>: solid or transparent; the one set is marked.
    /// </summary>
    public IReadOnlyList<MenuChoice> ExportBackgroundChoices { get; }

    /// <summary>
    /// Gets <em>Settings → Export → Theme</em>: same as the application, light or dark; the one set is marked.
    /// </summary>
    public IReadOnlyList<MenuChoice> ExportThemeChoices { get; }

    /// <summary>
    /// Gets <em>Settings → Theme</em>: System, Dark, Light.
    /// </summary>
    public IReadOnlyList<MenuChoice> ThemeChoices { get; }

    /// <summary>
    /// Gets a value indicating whether connection handles appear around the shape under the pointer.
    /// </summary>
    public bool ShowConnectionHandles => Value.ShowConnectionHandles;

    /// <summary>
    /// Gets <em>Settings → Connection Handles</em>: turns the handles on or off, and writes the setting.
    /// </summary>
    public AsyncRelayCommand ToggleConnectionHandlesCommand { get; }

    private AppSettings Value => _settings.Value;

    /// <summary>
    /// Applies a theme and writes it.
    /// </summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task that completes once the settings are written.</returns>
    public async Task SetThemeAsync(AppTheme theme)
    {
        Value.Theme = theme;
        _theme.Apply(theme);
        await _writer.SaveAsync();
        MenuChoice.Refresh(ThemeChoices);
    }

    /// <summary>
    /// Turns the connection handles on or off and writes the setting.
    /// </summary>
    /// <param name="show">Whether they appear.</param>
    /// <returns>A task that completes once the settings are written.</returns>
    public async Task SetShowConnectionHandlesAsync(bool show)
    {
        if (Value.ShowConnectionHandles == show)
        {
            return;
        }

        Value.ShowConnectionHandles = show;
        OnPropertyChanged(nameof(ShowConnectionHandles));
        await _writer.SaveAsync();
    }

    // Changes an export setting, writes the settings, and marks the choices made.
    private async Task SaveAsync(Action change)
    {
        change();
        await _writer.SaveAsync();
        MenuChoice.Refresh(ExportScaleChoices);
        MenuChoice.Refresh(ExportBackgroundChoices);
        MenuChoice.Refresh(ExportThemeChoices);
    }

    private static AsyncRelayCommand Command(Func<Task> execute)
        => new(execute, AsyncRelayCommandOptions.AllowConcurrentExecutions);
}
