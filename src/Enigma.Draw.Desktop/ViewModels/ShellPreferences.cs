using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Configuration;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// How the window is laid out around its page: the menu bar, the navigation bar, the title, the status bar and the
/// corners. Each change is applied at once and written at once.
/// </summary>
/// <remarks>
/// A setting is there as it is written, and — where the two differ — in the terms of Enigma.Avalonia.Desktop's shell, which
/// the window binds to.
/// </remarks>
public sealed class ShellPreferences : ObservableObject
{
    private readonly IConfig<AppSettings> _settings;
    private readonly ISettingsWriter _writer;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShellPreferences"/> class.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <param name="writer">Writes them after each change.</param>
    public ShellPreferences(IConfig<AppSettings> settings, ISettingsWriter writer)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
    }

    /// <summary>
    /// Gets where the menu bar is shown.
    /// </summary>
    public MenuBarPlacement MenuBarPlacement => Value.MenuBarPlacement;

    /// <summary>
    /// Gets <see cref="MenuBarPlacement"/> for the window.
    /// </summary>
    public ShellMenuBarPlacement MenuBarPosition => MenuBarPlacement switch
    {
        MenuBarPlacement.InTitleBar => ShellMenuBarPlacement.InTitleBar,
        _ => ShellMenuBarPlacement.BelowTitleBar,
    };

    /// <summary>
    /// Gets the side of the page the navigation bar is on.
    /// </summary>
    public NavigationBarSide NavigationBarSide => Value.NavigationBarSide;

    /// <summary>
    /// Gets <see cref="NavigationBarSide"/> for the window.
    /// </summary>
    public Dock NavigationBarDock => NavigationBarSide switch
    {
        NavigationBarSide.Right => Dock.Right,
        NavigationBarSide.Top => Dock.Top,
        NavigationBarSide.Bottom => Dock.Bottom,
        _ => Dock.Left,
    };

    /// <summary>
    /// Gets how the navigation bar draws its entries.
    /// </summary>
    public NavigationBarDisplay NavigationBarDisplay => Value.NavigationBarDisplay;

    /// <summary>
    /// Gets <see cref="NavigationBarDisplay"/> for the navigation bar.
    /// </summary>
    public NavigationDisplayMode NavigationDisplayMode => NavigationBarDisplay switch
    {
        NavigationBarDisplay.SmallIconAndTitle => NavigationDisplayMode.SmallIconWithTitleBeside,
        NavigationBarDisplay.LargeIcon => NavigationDisplayMode.LargeIconWithTooltip,
        NavigationBarDisplay.LargeIconAndTitle => NavigationDisplayMode.LargeIconWithTitleBelow,
        _ => NavigationDisplayMode.SmallIconWithTooltip,
    };

    /// <summary>
    /// Gets a value indicating whether the title is written in the title bar.
    /// </summary>
    public bool ShowWindowTitle => Value.ShowWindowTitle;

    /// <summary>
    /// Gets a value indicating whether the status bar is shown.
    /// </summary>
    public bool ShowStatusBar => Value.ShowStatusBar;

    /// <summary>
    /// Gets the radius of the window's corners, which has an effect where the application draws the window's frame.
    /// </summary>
    public int WindowCornerRadius => Value.WindowCornerRadius;

    /// <summary>
    /// Gets <see cref="WindowCornerRadius"/> for the window.
    /// </summary>
    public CornerRadius CornerRadius => new(WindowCornerRadius);

    private AppSettings Value => _settings.Value;

    /// <summary>
    /// Moves the menu bar, and writes where it is.
    /// </summary>
    /// <param name="placement">Where it is shown.</param>
    /// <returns>A task that completes once the settings are written.</returns>
    public Task SetMenuBarPlacementAsync(MenuBarPlacement placement)
        => SetAsync(() => Value.MenuBarPlacement = placement, nameof(MenuBarPlacement), nameof(MenuBarPosition));

    /// <summary>
    /// Moves the navigation bar, and writes where it is.
    /// </summary>
    /// <param name="side">The side of the page it is on.</param>
    /// <returns>A task that completes once the settings are written.</returns>
    public Task SetNavigationBarSideAsync(NavigationBarSide side)
        => SetAsync(() => Value.NavigationBarSide = side, nameof(NavigationBarSide), nameof(NavigationBarDock));

    /// <summary>
    /// Changes how the navigation bar draws its entries, and writes it.
    /// </summary>
    /// <param name="display">How they are drawn.</param>
    /// <returns>A task that completes once the settings are written.</returns>
    public Task SetNavigationBarDisplayAsync(NavigationBarDisplay display)
        => SetAsync(() => Value.NavigationBarDisplay = display, nameof(NavigationBarDisplay), nameof(NavigationDisplayMode));

    /// <summary>
    /// Shows or hides the title in the title bar, and writes the setting.
    /// </summary>
    /// <param name="show">Whether it is written there.</param>
    /// <returns>A task that completes once the settings are written.</returns>
    public Task SetShowWindowTitleAsync(bool show) => SetAsync(() => Value.ShowWindowTitle = show, nameof(ShowWindowTitle));

    /// <summary>
    /// Shows or hides the status bar, and writes the setting.
    /// </summary>
    /// <param name="show">Whether it is shown.</param>
    /// <returns>A task that completes once the settings are written.</returns>
    public Task SetShowStatusBarAsync(bool show) => SetAsync(() => Value.ShowStatusBar = show, nameof(ShowStatusBar));

    /// <summary>
    /// Rounds the window's corners, and writes their radius.
    /// </summary>
    /// <param name="radius">
    /// The radius; the nearest one allowed is taken, as a file with any other would be refused at the next start.
    /// </param>
    /// <returns>A task that completes once the settings are written.</returns>
    public Task SetWindowCornerRadiusAsync(int radius)
        => SetAsync(
            () => Value.WindowCornerRadius = Math.Clamp(radius, AppSettings.MinWindowCornerRadius, AppSettings.MaxWindowCornerRadius),
            nameof(WindowCornerRadius),
            nameof(CornerRadius));

    private async Task SetAsync(Action change, params string[] properties)
    {
        change();
        Array.ForEach(properties, OnPropertyChanged);
        await _writer.SaveAsync();
    }
}
