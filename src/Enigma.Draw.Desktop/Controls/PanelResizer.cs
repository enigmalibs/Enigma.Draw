using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;

namespace Enigma.Draw.Desktop.Controls;

/// <summary>
/// Which edge of its panel a <see cref="PanelResizer"/> sits on.
/// </summary>
public enum PanelEdge
{
    /// <summary>The panel's right edge: dragging right widens it (a panel on the left of the window).</summary>
    Right,

    /// <summary>The panel's left edge: dragging left widens it (a panel on the right of the window).</summary>
    Left,
}

/// <summary>
/// The draggable border of a side panel: a thin strip over the panel's inner edge that changes the
/// panel's width while it is dragged, and runs a command once it is let go. Its look comes from the
/// window's styles.
/// </summary>
public sealed class PanelResizer : Thumb
{
    /// <summary>
    /// Defines the <see cref="PanelWidth"/> property; two-way by default.
    /// </summary>
    public static readonly StyledProperty<double> PanelWidthProperty =
        AvaloniaProperty.Register<PanelResizer, double>(nameof(PanelWidth), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// Defines the <see cref="Edge"/> property.
    /// </summary>
    public static readonly StyledProperty<PanelEdge> EdgeProperty =
        AvaloniaProperty.Register<PanelResizer, PanelEdge>(nameof(Edge));

    /// <summary>
    /// Defines the <see cref="CompletedCommand"/> property.
    /// </summary>
    public static readonly StyledProperty<ICommand?> CompletedCommandProperty =
        AvaloniaProperty.Register<PanelResizer, ICommand?>(nameof(CompletedCommand));

    /// <summary>
    /// Initializes a new instance of the <see cref="PanelResizer"/> class.
    /// </summary>
    public PanelResizer()
    {
        Cursor = new Cursor(StandardCursorType.SizeWestEast);
        DragDelta += (_, e) => Resize(e.Vector.X);
        DragCompleted += (_, _) =>
        {
            if (CompletedCommand is { } command && command.CanExecute(null))
            {
                command.Execute(null);
            }
        };
    }

    /// <summary>
    /// Gets or sets the width of the panel; whoever it is bound to keeps it in range.
    /// </summary>
    public double PanelWidth
    {
        get => GetValue(PanelWidthProperty);
        set => SetValue(PanelWidthProperty, value);
    }

    /// <summary>
    /// Gets or sets which edge of the panel the strip sits on, which decides which way widens it.
    /// </summary>
    public PanelEdge Edge
    {
        get => GetValue(EdgeProperty);
        set => SetValue(EdgeProperty, value);
    }

    /// <summary>
    /// Gets or sets the command run when a drag ends, to save the width.
    /// </summary>
    public ICommand? CompletedCommand
    {
        get => GetValue(CompletedCommandProperty);
        set => SetValue(CompletedCommandProperty, value);
    }

    /// <summary>
    /// Moves the edge: the strip moves with the panel's edge, so each drag step is measured from where
    /// the strip now is.
    /// </summary>
    /// <param name="dx">How far the pointer moved right of the strip's grab point, in pixels.</param>
    public void Resize(double dx) => PanelWidth += Edge == PanelEdge.Right ? dx : -dx;
}
