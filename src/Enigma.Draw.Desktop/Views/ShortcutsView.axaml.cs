using Avalonia.Controls;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The keyboard and mouse reference's content.
/// </summary>
public partial class ShortcutsView : UserControl
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ShortcutsView"/> class.
    /// </summary>
    public ShortcutsView()
    {
        InitializeComponent();

        // The focus goes into the dialog: the arrows scroll the reference, and Esc reaches the dialog,
        // which closes on it.
        Loaded += (_, _) => Scroller.Focus();
    }
}
