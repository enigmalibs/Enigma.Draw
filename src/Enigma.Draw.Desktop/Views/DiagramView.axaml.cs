using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.Rendering;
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
    /// Gets the menu of the selected connectors.
    /// </summary>
    public ContextMenu ConnectorMenu => (ContextMenu)Resources["ConnectorMenu"]!;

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

        // A shape's text runs over several lines; a connector label and a UML row are one line, a
        // member or a literal read from the left.
        bool multiLine = target.Part == TextEditPart.ShapeText;
        bool leftAligned = target.Part is TextEditPart.UmlAttribute or TextEditPart.UmlOperation or TextEditPart.UmlLiteral;
        _editing = target;
        InlineEditor.AcceptsReturn = multiLine;
        InlineEditor.TextWrapping = multiLine ? TextWrapping.Wrap : TextWrapping.NoWrap;
        InlineEditor.TextAlignment = leftAligned ? TextAlignment.Left : TextAlignment.Center;
        InlineEditor.HorizontalContentAlignment = leftAligned ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        InlineEditor.PlaceholderText = PlaceholderOf(target.Part);
        AutomationProperties.SetName(InlineEditor, NameOf(target.Part));
        TextStyle font = TextEditing.FontOf(session.Editor.Document, target);
        InlineEditor.FontSize = font.FontSize * viewport.Zoom;

        if (font.FontFamily is null)
        {
            InlineEditor.ClearValue(TemplatedControl.FontFamilyProperty);
        }
        else
        {
            InlineEditor.FontFamily = AvaloniaTextMeasurer.FamilyOf(font.FontFamily);
        }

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
        ConnectorMenu.Close();

        ContextMenu menu = target.Kind switch
        {
            ContextTargetKind.Canvas => CanvasMenu,
            ContextTargetKind.Connector => ConnectorMenu,
            _ => ShapeMenu,
        };
        MainWindowViewModel? main = TopLevel.GetTopLevel(this)?.DataContext as MainWindowViewModel;

        if (main is not null)
        {
            FillMenus(main);
        }

        CanvasMenu.DataContext = main;
        ShapeMenu.DataContext = main;
        ConnectorMenu.DataContext = main;
        menu.Open(Canvas);
    }

    // The submenus whose entries come from lists: the palette's shapes and connector kinds, and the
    // palette colours.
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

        // A kind arms the drawing of a connector, as in the palette.
        MenuItem addConnector = TaggedItem(CanvasMenu, "AddConnector");

        foreach (ConnectorGroupViewModel connectorGroup in main.Palette.ConnectorGroups)
        {
            MenuItem group = new() { Header = connectorGroup.Name };

            foreach (ConnectorItemViewModel item in connectorGroup.Items)
            {
                group.Items.Add(new MenuItem
                {
                    Header = item.DisplayName,
                    Command = item.StartCommand,
                    Icon = new ConnectorThumbnail { Kind = item.Kind, Width = 40, Height = 16 },
                });
            }

            addConnector.Items.Add(group);
        }

        FillColours(TaggedItem(ShapeMenu, "Colour"), main);
        FillColours(TaggedItem(ConnectorMenu, "Colour"), main);

        // The kinds, standard then UML, a line between the two groups.
        MenuItem kind = TaggedItem(ConnectorMenu, "Kind");
        ControlTheme? choiceTheme = this.TryFindResource("MenuChoiceItem", ActualThemeVariant, out object? found) ? found as ControlTheme : null;

        for (int i = 0; i < main.Connectors.KindChoices.Count; i++)
        {
            if (i > 0 && ConnectorCatalog.All[i].Family != ConnectorCatalog.All[i - 1].Family)
            {
                kind.Items.Add(new Separator());
            }

            kind.Items.Add(ChoiceItem(main.Connectors.KindChoices[i], choiceTheme));
        }

        MenuItem routing = TaggedItem(ConnectorMenu, "Routing");

        foreach (MenuChoice choice in main.Connectors.RoutingChoices)
        {
            routing.Items.Add(ChoiceItem(choice, choiceTheme));
        }
    }

    private static void FillColours(MenuItem colour, MainWindowViewModel main)
    {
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

    // A radio item that follows its choice: the window's MenuChoiceItem theme binds it to the choice.
    private static MenuItem ChoiceItem(MenuChoice choice, ControlTheme? theme)
        => theme is not null
            ? new MenuItem { DataContext = choice, Theme = theme }
            : new MenuItem
            {
                Header = choice.Header,
                Command = choice.Command,
                ToggleType = MenuItemToggleType.Radio,
                GroupName = choice.Group,
                IsChecked = choice.IsCurrent,
            };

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
            case Key.Enter when !e.KeyModifiers.HasFlag(KeyModifiers.Shift) || _editing?.Part != TextEditPart.ShapeText:
                e.Handled = true;
                Commit(CommitReason.Enter);
                break;
            case Key.Tab when _editing is { } editing && TextEditing.IsUml(editing.Part):
                // Handled, so the focus stays: the next row opens in the same box.
                e.Handled = true;
                Commit(CommitReason.Tab);
                break;
            case Key.Escape:
                e.Handled = true;
                Close();
                break;
        }
    }

    private static string? PlaceholderOf(TextEditPart part) => part switch
    {
        TextEditPart.UmlAttribute => "+ name: Type",
        TextEditPart.UmlOperation => "+ Operation(arg: Type): Type",
        TextEditPart.UmlLiteral => "LITERAL",
        _ => null,
    };

    private static string NameOf(TextEditPart part) => part switch
    {
        TextEditPart.ConnectorLabel => "Connector label",
        TextEditPart.UmlName => "Classifier name",
        TextEditPart.UmlAttribute => "Attribute",
        TextEditPart.UmlOperation => "Operation",
        TextEditPart.UmlLiteral => "Literal",
        _ => "Shape text",
    };

    /// <summary>
    /// Ends the text edit in progress, if any, and keeps its text, as clicking elsewhere does.
    /// </summary>
    internal void CommitPendingInput() => Commit(CommitReason.FocusLost);

    /// <summary>
    /// Gives the keyboard to the canvas.
    /// </summary>
    /// <returns><see langword="false"/> when the canvas cannot take it.</returns>
    internal bool FocusCanvas() => Canvas.Focus();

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
