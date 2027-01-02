using System;
using Enigma.Draw.Core.Editing;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The session of the active tab, for the commands that act on it.
/// </summary>
public sealed class ActiveSession
{
    private DiagramSession? _session;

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
    /// <remarks>
    /// It also reads as <see langword="null"/> while <see cref="IsShown"/> is <see langword="false"/>, whatever it was set
    /// to, and as the active tab's again afterwards.
    /// </remarks>
    public DiagramSession? Current
    {
        get => IsShown ? _session : null;
        set
        {
            if (ReferenceEquals(_session, value))
            {
                return;
            }

            DiagramSession? before = Current;

            if (_session is { } previous)
            {
                previous.Editor.Changed -= OnStateChanged;
                previous.Viewport.Changed -= OnStateChanged;
            }

            _session = value;

            if (value is not null)
            {
                value.Editor.Changed += OnStateChanged;
                value.Viewport.Changed += OnStateChanged;
            }

            Announce(before);
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the active tab is on screen. Behind another page it is not, and no command
    /// may act on a diagram nobody sees.
    /// </summary>
    public bool IsShown
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            DiagramSession? before = Current;
            field = value;
            Announce(before);
        }
    } = true;

    private void Announce(DiagramSession? before)
    {
        if (!ReferenceEquals(before, Current))
        {
            CurrentChanged?.Invoke(this, EventArgs.Empty);
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (IsShown)
        {
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
