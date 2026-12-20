using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The main window's binding root: it exposes each part of the window as a property and holds no logic
/// of its own.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="settings">The Settings menu.</param>
    public MainWindowViewModel(SettingsMenuViewModel settings)
    {
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        ExitCommand = new RelayCommand(Exit);
    }

    /// <summary>
    /// Gets the window title.
    /// </summary>
    public string Title => AppInfo.DisplayName;

    /// <summary>
    /// Gets the Settings menu.
    /// </summary>
    public SettingsMenuViewModel Settings { get; }

    /// <summary>
    /// Gets the command behind <em>File → Exit</em>.
    /// </summary>
    public RelayCommand ExitCommand { get; }

    // Closing the window rather than shutting the lifetime down, so that the window's Closing handler
    // sees the exit like any other close.
    private static void Exit()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window })
        {
            window.Close();
        }
    }
}
