using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The status bar.
/// </summary>
public sealed class StatusBarViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StatusBarViewModel"/> class.
    /// </summary>
    /// <param name="messages">The last thing the application said.</param>
    public StatusBarViewModel(StatusMessages messages)
        => Messages = messages ?? throw new ArgumentNullException(nameof(messages));

    /// <summary>
    /// Gets the last thing the application said.
    /// </summary>
    public StatusMessages Messages { get; }
}
