using System;
using System.Collections.Generic;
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
    }

    /// <summary>
    /// Gets <em>Settings → Theme</em>: System, Dark, Light.
    /// </summary>
    public IReadOnlyList<MenuChoice> ThemeChoices { get; }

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

    private static AsyncRelayCommand Command(Func<Task> execute)
        => new(execute, AsyncRelayCommandOptions.AllowConcurrentExecutions);
}
