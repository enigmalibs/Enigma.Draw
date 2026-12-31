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
    /// Gets or sets where the active document's title comes from — its tab's, read each time so a
    /// later Save As is followed; <see langword="null"/> without a tab.
    /// </summary>
    public Func<string>? TitleSource { get; set; }

    /// <summary>
    /// Gets the active document's title, e.g. <c>diagram.edraw</c> or <c>Untitled-1</c>;
    /// <see langword="null"/> without a tab.
    /// </summary>
    public string? Title => TitleSource?.Invoke();

    /// <summary>
    /// Gets or sets what puts the text being typed into the document. The window supplies it: a text box
    /// hands its text over when it loses the focus, and a keyboard shortcut does not take the focus.
    /// </summary>
    public Action? PendingInputCommitter { get; set; }

    /// <summary>
    /// Puts the text being typed, if any, into the active document. For a command to call before it reads
    /// a document or leaves it.
    /// </summary>
    public void CommitPendingInput() => PendingInputCommitter?.Invoke();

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
