using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The icon picker's content: search, weight, and the icons found.
/// </summary>
/// <remarks>
/// The content dialog shows its content in a vertical scroll viewer, which would let the icon list
/// grow to its full height and scroll the whole picker. Inside one, the picker takes the viewer's
/// height instead, so the search row and the summary stay put and only the icons scroll.
/// </remarks>
public partial class IconPickerView : UserControl
{
    private ScrollViewer? _scroller;

    /// <summary>
    /// Initializes a new instance of the <see cref="IconPickerView"/> class.
    /// </summary>
    public IconPickerView()
    {
        InitializeComponent();

        // The search comes first. Left alone, the dialog would focus Cancel, its only button that can be
        // pressed until an icon is chosen.
        Loaded += (_, _) => SearchBox.Focus();
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _scroller = this.FindAncestorOfType<ScrollViewer>();

        if (_scroller is not null)
        {
            _scroller.PropertyChanged += OnScrollerChanged;
            FitTo(_scroller);
        }
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_scroller is not null)
        {
            _scroller.PropertyChanged -= OnScrollerChanged;
            _scroller = null;
            ClearValue(HeightProperty);
        }

        base.OnDetachedFromVisualTree(e);
    }

    private void OnScrollerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == BoundsProperty && sender is ScrollViewer scroller)
        {
            FitTo(scroller);
        }
    }

    // Whole pixels, so rounding never shows the viewer's scroll bar.
    private void FitTo(ScrollViewer scroller)
    {
        double height = System.Math.Floor(scroller.Bounds.Height - scroller.Padding.Top - scroller.Padding.Bottom);

        if (height > 0)
        {
            Height = height;
        }
    }
}
