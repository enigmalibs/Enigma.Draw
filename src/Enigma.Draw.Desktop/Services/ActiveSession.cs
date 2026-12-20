using System;
using Enigma.Draw.Core.Editing;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The session of the active tab, for the commands that act on it.
/// </summary>
public sealed class ActiveSession
{
    /// <summary>
    /// Raised when another session becomes the active one.
    /// </summary>
    public event EventHandler? CurrentChanged;

    /// <summary>
    /// Raised when the active session's document or viewport changes, and when another session becomes active.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// Gets or sets the active tab's session; <see langword="null"/> when no tab is open.
    /// </summary>
    public DiagramSession? Current
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            if (field is { } previous)
            {
                previous.Editor.Changed -= OnStateChanged;
                previous.Viewport.Changed -= OnStateChanged;
            }

            field = value;

            if (value is not null)
            {
                value.Editor.Changed += OnStateChanged;
                value.Viewport.Changed += OnStateChanged;
            }

            CurrentChanged?.Invoke(this, EventArgs.Empty);
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnStateChanged(object? sender, EventArgs e) => StateChanged?.Invoke(this, EventArgs.Empty);
}
