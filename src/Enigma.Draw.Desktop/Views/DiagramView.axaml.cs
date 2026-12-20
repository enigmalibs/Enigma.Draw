using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.ViewModels;
using LayoutCanvas = Avalonia.Controls.Canvas;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// One document's drawing surface, and the editor that edits its texts in place.
/// </summary>
public partial class DiagramView : UserControl
{
    /// <summary>The smallest width of the in-place editor, in pixels.</summary>
    public const double MinEditorWidth = 80;

    /// <summary>The smallest height of the in-place editor, in pixels.</summary>
    public const double MinEditorHeight = 28;

    /// <summary>The size of a shape's text at 100 %.</summary>
    public const double EditorFontSize = 13;

    private DiagramSession? _session;
    private TextEditTarget? _editing;
    private bool _menusFilled;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramView"/> class.
    /// </summary>
    public DiagramView()
    {
        InitializeComponent();

        // Tunnelling, so Enter and Escape are seen before the text box acts on them.
        InlineEditor.AddHandler(KeyDownEvent, OnEditorKeyDown, RoutingStrategies.Tunnel);
        InlineEditor.LostFocus += (_, _) => Commit(CommitReason.FocusLost);
    }

    /// <summary>
    /// Gets the text being edited, or <see langword="null"/> when the editor is closed.
    /// </summary>
    public TextEditTarget? Editing => _editing;

    /// <summary>
    /// Gets the menu of empty canvas.
    /// </summary>
    public ContextMenu CanvasMenu => (ContextMenu)Resources["CanvasMenu"]!;

    /// <summary>
    /// Gets the menu of the selected shapes.
    /// </summary>
    public ContextMenu ShapeMenu => (ContextMenu)Resources["ShapeMenu"]!;

    /// <summary>
    /// Opens the editor over a text.
    /// </summary>
    /// <param name="target">The text.</param>
    public void BeginEdit(TextEditTarget target)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (_session is not { } session)
        {
            return;
        }

        Viewport viewport = session.Viewport;
        Rect2D world = TextEditing.GetWorldBounds(session, target);
        Point2D topLeft = viewport.ToScreen(world.TopLeft);
        double width = Math.Max(MinEditorWidth, world.Width * viewport.Zoom);
        double height = Math.Max(MinEditorHeight, world.Height * viewport.Zoom);
        Point2D centre = viewport.ToScreen(world.Center);

        _editing = target;
        InlineEditor.FontSize = EditorFontSize * viewport.Zoom;
        InlineEditor.Width = width;
        InlineEditor.Height = height;
        LayoutCanvas.SetLeft(InlineEditor, world.Width * viewport.Zoom >= MinEditorWidth ? topLeft.X : centre.X - (width / 2));
        LayoutCanvas.SetTop(InlineEditor, world.Height * viewport.Zoom >= MinEditorHeight ? topLeft.Y : centre.Y - (height / 2));
        InlineEditor.Text = TextEditing.GetText(session.Editor.Document, target);
        InlineEditor.IsVisible = true;
        InlineEditor.SelectAll();
        InlineEditor.Focus();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Attach((DataContext as DocumentTabViewModel)?.Session);
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Attach(null);
        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Attach((DataContext as DocumentTabViewModel)?.Session);
    }

    private void Attach(DiagramSession? session)
    {
        if (ReferenceEquals(_session, session))
        {
            return;
        }

        // A switch of tab ends the edit on the tab left.
        Commit(CommitReason.FocusLost);

        if (_session is { } previous)
        {
            previous.Interaction.TextEditRequested -= OnTextEditRequested;
            previous.Interaction.ContextRequested -= OnContextRequested;
            previous.Viewport.Changed -= OnViewportChanged;
        }

        _session = session;

        if (session is not null)
        {
            session.Interaction.TextEditRequested += OnTextEditRequested;
            session.Interaction.ContextRequested += OnContextRequested;
            session.Viewport.Changed += OnViewportChanged;
        }
    }

    private void OnContextRequested(object? sender, ContextTarget target)
    {
        CanvasMenu.Close();
        ShapeMenu.Close();

        ContextMenu menu = target.Kind == ContextTargetKind.Canvas ? CanvasMenu : ShapeMenu;
        MainWindowViewModel? main = TopLevel.GetTopLevel(this)?.DataContext as MainWindowViewModel;

        if (main is not null)
        {
            FillMenus(main);
        }

        CanvasMenu.DataContext = main;
        ShapeMenu.DataContext = main;
        menu.Open(Canvas);
    }

    // The submenus whose entries come from lists: the palette's shapes and the palette colours.
    private void FillMenus(MainWindowViewModel main)
    {
        if (_menusFilled)
        {
            return;
        }

        _menusFilled = true;
        MenuItem addShape = TaggedItem(CanvasMenu, "AddShape");

        foreach (PaletteCategoryViewModel category in main.Palette.Categories)
        {
            MenuItem group = new() { Header = category.Name };

            foreach (PaletteItemViewModel item in category.Items)
            {
                group.Items.Add(new MenuItem { Header = item.DisplayName, Command = item.AddHereCommand });
            }

            addShape.Items.Add(group);
        }

        MenuItem colour = TaggedItem(ShapeMenu, "Colour");

        foreach (ColorSwatchViewModel swatch in main.Inspector.Colors)
        {
            colour.Items.Add(new MenuItem
            {
                Header = swatch.Name,
                Command = swatch.SelectCommand,
                Icon = new ColorSwatch { Color = swatch.Color, Width = 20, Height = 20 },
            });
        }
    }

    private static MenuItem TaggedItem(ContextMenu menu, string tag)
        => menu.Items.OfType<MenuItem>().Single(item => item.Tag as string == tag);

    private void OnTextEditRequested(object? sender, TextEditTarget target)
    {
        Commit(CommitReason.FocusLost);
        BeginEdit(target);
    }

    // The editor is placed for one zoom and pan: a move of the view ends the edit.
    private void OnViewportChanged(object? sender, EventArgs e) => Commit(CommitReason.FocusLost);

    private void OnEditorKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter when !e.KeyModifiers.HasFlag(KeyModifiers.Shift):
                e.Handled = true;
                Commit(CommitReason.Enter);
                break;
            case Key.Escape:
                e.Handled = true;
                Close();
                break;
        }
    }

    private void Commit(CommitReason reason)
    {
        if (_editing is not { } target || _session is not { } session)
        {
            return;
        }

        // Cleared first: hiding the box takes its focus, which would commit a second time.
        _editing = null;
        string text = (InlineEditor.Text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal);

        if (TextEditing.Commit(session, target, text, reason) is { } next)
        {
            BeginEdit(next);
            return;
        }

        Close();
    }

    private void Close()
    {
        _editing = null;

        if (InlineEditor.IsVisible)
        {
            InlineEditor.IsVisible = false;
            Canvas.Focus();
        }
    }
}
