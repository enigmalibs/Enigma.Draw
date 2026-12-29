using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The status bar.
/// </summary>
public sealed class StatusBarViewModel : ObservableObject
{
    private readonly ActiveSession _active;

    /// <summary>
    /// Initializes a new instance of the <see cref="StatusBarViewModel"/> class.
    /// </summary>
    /// <param name="messages">The last thing the application said.</param>
    /// <param name="active">The active tab's session.</param>
    /// <param name="view">The View commands, for the zoom presets.</param>
    public StatusBarViewModel(StatusMessages messages, ActiveSession active, ViewCommandsViewModel view)
    {
        Messages = messages ?? throw new ArgumentNullException(nameof(messages));
        _active = active ?? throw new ArgumentNullException(nameof(active));
        ArgumentNullException.ThrowIfNull(view);

        ZoomPresets =
        [
            Preset("50 %", 0.5),
            Preset("100 %", 1),
            Preset("200 %", 2),
            new MenuChoice("Fit", "zoom", () => false, view.ZoomToFitCommand),
        ];

        _active.StateChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(ZoomText));
            OnPropertyChanged(nameof(SelectionText));
            OnPropertyChanged(nameof(HasSession));
            MenuChoice.Refresh(ZoomPresets);
        };
    }

    /// <summary>
    /// Gets the last thing the application said.
    /// </summary>
    public StatusMessages Messages { get; }

    /// <summary>
    /// Gets a value indicating whether a document is shown, so its zoom is.
    /// </summary>
    public bool HasSession => _active.Current is not null;

    /// <summary>
    /// Gets the active document's zoom, e.g. <c>100 %</c>; empty without one.
    /// </summary>
    public string ZoomText => _active.Current is { } session
        ? string.Create(CultureInfo.InvariantCulture, $"{Math.Round(session.Viewport.Zoom * 100):0} %")
        : string.Empty;

    /// <summary>
    /// Gets what is selected: <c>120 × 60 at 30°</c> for one shape, <c>3 selected</c> for several;
    /// empty for none.
    /// </summary>
    public string SelectionText
    {
        get
        {
            if (_active.Current?.Editor is not { Selection.Count: > 0 } editor)
            {
                return string.Empty;
            }

            if (editor.Selection.Count == 1 && editor.SelectedShapes is [{ } shape])
            {
                return string.Create(
                    CultureInfo.InvariantCulture,
                    $"{shape.Width:0.##} × {shape.Height:0.##} at {shape.Rotation:0.##}°");
            }

            return string.Create(CultureInfo.InvariantCulture, $"{editor.Selection.Count} selected");
        }
    }

    /// <summary>
    /// Gets the zoom levels offered by the zoom item's menu.
    /// </summary>
    public IReadOnlyList<MenuChoice> ZoomPresets { get; }

    private MenuChoice Preset(string header, double zoom)
        => new(
            header,
            "zoom",
            () => _active.Current is { } session && Math.Abs(session.Viewport.Zoom - zoom) < 1e-9,
            new RelayCommand(() => _active.Current?.Viewport.ZoomTo(zoom)));
}
