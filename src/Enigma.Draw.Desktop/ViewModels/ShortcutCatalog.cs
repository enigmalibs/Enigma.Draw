using System.Collections.Generic;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// One line of the keyboard and mouse reference.
/// </summary>
/// <param name="Keys">The keys or the gesture, e.g. <c>Ctrl+Shift+S</c>; alternatives are separated by <c> / </c>.</param>
/// <param name="Action">What it does.</param>
public sealed record ShortcutEntry(string Keys, string Action);

/// <summary>
/// One group of the keyboard and mouse reference.
/// </summary>
/// <param name="Name">Its heading, e.g. <c>File</c>.</param>
/// <param name="Entries">Its lines, in order.</param>
public sealed record ShortcutGroup(string Name, IReadOnlyList<ShortcutEntry> Entries);

/// <summary>
/// The keyboard and mouse reference. Written by hand — mouse gestures and modifier keys are nowhere
/// else to be read — and checked against the window's key bindings by a test.
/// </summary>
public static class ShortcutCatalog
{
    /// <summary>
    /// Gets the groups: File, Edit, View, Arrange and Canvas.
    /// </summary>
    public static IReadOnlyList<ShortcutGroup> Groups { get; } =
    [
        new("File",
        [
            new("Ctrl+N", "New diagram"),
            new("Ctrl+O", "Open…"),
            new("Ctrl+S", "Save"),
            new("Ctrl+Shift+S", "Save as…"),
            new("Ctrl+W", "Close the tab"),
            new("Ctrl+Tab", "Next tab"),
            new("Ctrl+Shift+Tab", "Previous tab"),
        ]),
        new("Edit",
        [
            new("Ctrl+Z", "Undo"),
            new("Ctrl+Y / Ctrl+Shift+Z", "Redo"),
            new("Ctrl+X", "Cut"),
            new("Ctrl+C", "Copy"),
            new("Ctrl+V", "Paste"),
            new("Ctrl+D", "Duplicate"),
            new("Delete", "Delete the selection"),
            new("Ctrl+A", "Select all"),
            new("Ctrl+Shift+C", "Copy as PNG"),
            new("F2", "Edit the text or the label"),
        ]),
        new("View",
        [
            new("Ctrl++", "Zoom in"),
            new("Ctrl+-", "Zoom out"),
            new("Ctrl+0", "Reset zoom"),
            new("Ctrl+1", "Zoom to fit"),
            new("Ctrl+Home", "Go to the origin"),
            new("Ctrl+,", "Settings; Esc goes back to the diagrams"),
            new("F1", "This reference"),
        ]),
        new("Arrange",
        [
            new("Ctrl+Shift+F", "Bring to front"),
            new("Ctrl+Shift+B", "Send to back"),
            new("Ctrl+L", "Pin or unpin"),
            new("Ctrl+R", "Rotate 90° clockwise"),
            new("Ctrl+Shift+R", "Reset rotation"),
        ]),
        new("Canvas",
        [
            new("Click a palette shape, then the canvas", "Place the shape where you click"),
            new("Click / Shift+click", "Select / add to or remove from the selection"),
            new("Drag on empty canvas", "Select the shapes in the rectangle, or its connectors when it holds no shape"),
            new("Drag", "Move the selection"),
            new("Shift while dragging", "Move along one axis"),
            new("Arrows / Shift+arrows / Ctrl+arrows", "Move by 1 / 10 / 50"),
            new("Drag a handle", "Resize"),
            new("Shift while resizing", "Keep the proportions"),
            new("Drag the rotate handle", "Rotate"),
            new("Shift / Ctrl while rotating", "Rotate in 15° / 5° steps"),
            new("Double-click the rotate handle", "Back to 0°"),
            new("Ctrl+wheel", "Zoom"),
            new("Wheel / Shift+wheel", "Scroll up and down / sideways"),
            new("Middle-drag / Space+drag", "Pan"),
            new("Pick a connector, then drag between shapes", "Connect two shapes with that kind"),
            new("Drag from a connection handle", "Connect two shapes (Settings → Connection Handles)"),
            new("Drag a connector end onto a shape's side", "Attach it at that point; drop inside the shape for the automatic side"),
            new("Double-click", "Edit the text; in a class, Enter adds a row, Tab goes to the other compartment"),
            new("Right-click / Menu key", "Context menu"),
            new("Esc / right-click while placing", "Stop placing or connecting"),
            new("Esc", "Cancel, or clear the selection"),
        ]),
    ];
}
