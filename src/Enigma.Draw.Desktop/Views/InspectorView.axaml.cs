using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Enigma.Draw.Desktop.Controls;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The inspector panel, on the right of the window.
/// </summary>
public partial class InspectorView : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InspectorView"/> class.
    /// </summary>
    public InspectorView()
    {
        InitializeComponent();

        // Enter in a number field hands the focus back to the canvas, which commits the field.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// Puts what is typed in the field that has the focus into the document. The caret stays in the field,
    /// so that typing goes on there.
    /// </summary>
    internal void CommitPendingInput()
    {
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not TextBox box || !this.IsVisualAncestorOf(box))
        {
            return;
        }

        // A field hands its value over when it loses the focus.
        FocusCanvas();

        if (box.IsAttachedToVisualTree() && box.IsEffectivelyVisible)
        {
            box.Focus();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.Source is not Visual source || source.FindAncestorOfType<DoubleEditor>(includeSelf: true) is null)
        {
            return;
        }

        FocusCanvas();
        e.Handled = true;
    }

    private void FocusCanvas()
    {
        DiagramCanvas? canvas = TopLevel.GetTopLevel(this)?
            .GetVisualDescendants()
            .OfType<DiagramCanvas>()
            .FirstOrDefault(candidate => candidate.IsEffectivelyVisible);

        // Without a document there is nothing to commit to; the window takes the focus instead.
        if (canvas is not null)
        {
            canvas.Focus();
        }
        else
        {
            TopLevel.GetTopLevel(this)?.Focus();
        }
    }
}
