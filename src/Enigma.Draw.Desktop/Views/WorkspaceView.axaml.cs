using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Draw.Desktop.ViewModels;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The tab strip over the active document.
/// </summary>
public partial class WorkspaceView : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WorkspaceView"/> class.
    /// </summary>
    public WorkspaceView()
    {
        InitializeComponent();

        // The tab menu is about the tab it is asked for over, which a right press does not select.
        // Tunnelling, so the press is taken before the list selects with it.
        TabMenu.DataContext = null;
        Tabs.AddHandler(PointerPressedEvent, OnTabsPointerPressed, RoutingStrategies.Tunnel);
        Tabs.AddHandler(PointerReleasedEvent, OnTabsPointerReleased, RoutingStrategies.Bubble);
        Tabs.AddHandler(ContextRequestedEvent, OnTabsContextRequested, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// Ends the text edit in progress on the canvas, if any, and keeps its text.
    /// </summary>
    internal void CommitPendingInput() => Diagram.CommitPendingInput();

    /// <summary>
    /// Gives the keyboard to the canvas.
    /// </summary>
    /// <returns><see langword="false"/> when no diagram is shown.</returns>
    internal bool FocusCanvas() => Diagram.FocusCanvas();

    private static DocumentTabViewModel? TabUnder(object? source)
        => (source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.DataContext as DocumentTabViewModel;

    private void OnTabsPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        PointerUpdateKind kind = e.GetCurrentPoint(Tabs).Properties.PointerUpdateKind;

        // A right or middle press must not show the tab: the menu is about it, and a middle click closes it.
        if (kind is PointerUpdateKind.RightButtonPressed or PointerUpdateKind.MiddleButtonPressed && TabUnder(e.Source) is not null)
        {
            e.Handled = true;
        }
    }

    private void OnTabsPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton != MouseButton.Middle || TabUnder(e.Source) is not { } tab)
        {
            return;
        }

        e.Handled = true;

        if (DataContext is WorkspaceViewModel workspace)
        {
            workspace.CloseTabCommand.Execute(tab);
        }
    }

    private void OnTabsContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        if (TabUnder(e.Source) is not { } tab)
        {
            // Only a tab has a menu; the strip's empty part has none.
            e.Handled = true;
            return;
        }

        TabMenu.DataContext = tab;
    }
}
