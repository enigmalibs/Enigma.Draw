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

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.Source is not Visual source || source.FindAncestorOfType<DoubleEditor>(includeSelf: true) is null)
        {
            return;
        }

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

        e.Handled = true;
    }
}
