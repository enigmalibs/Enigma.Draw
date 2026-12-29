using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// One colour of the inspector's Style section.
/// </summary>
public sealed class ColorSwatchViewModel : ObservableObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ColorSwatchViewModel"/> class.
    /// </summary>
    /// <param name="color">The palette colour.</param>
    /// <param name="selectCommand">Gives it to the selection.</param>
    public ColorSwatchViewModel(ShapeColor color, ICommand selectCommand)
    {
        Color = color;
        SelectCommand = selectCommand ?? throw new ArgumentNullException(nameof(selectCommand));
    }

    /// <summary>Gets the palette colour.</summary>
    public ShapeColor Color { get; }

    /// <summary>Gets its name, e.g. <c>Blue</c>.</summary>
    public string Name => Color.ToString();

    /// <summary>Gets the command that gives it to the selection.</summary>
    public ICommand SelectCommand { get; }

    /// <summary>Gets a value indicating whether every selected element has it.</summary>
    public bool IsCurrent { get; internal set => SetProperty(ref field, value); }
}

/// <summary>
/// The inspector panel: the selection's colour, text and geometry. Every field reads the document
/// again after each change, so a refused value snaps back. With several shapes selected, a geometry
/// field shows the value they share — none when they differ — and a value typed in it goes to them all.
/// </summary>
public sealed class InspectorViewModel : ObservableObject
{
    private readonly ActiveSession _active;
    private readonly IIconPicker _iconPicker;
    private readonly IFontCatalog _fonts;
    private bool _refreshing;

    /// <summary>
    /// Initializes a new instance of the <see cref="InspectorViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    /// <param name="arrange">The Arrange commands, for the Arrange section.</param>
    /// <param name="iconPicker">Asks for an icon shape's new icon.</param>
    /// <param name="fonts">The font families offered for a shape's text.</param>
    public InspectorViewModel(ActiveSession active, ArrangeCommandsViewModel arrange, IIconPicker iconPicker, IFontCatalog fonts)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        Arrange = arrange ?? throw new ArgumentNullException(nameof(arrange));
        _iconPicker = iconPicker ?? throw new ArgumentNullException(nameof(iconPicker));
        _fonts = fonts ?? throw new ArgumentNullException(nameof(fonts));
        ChangeIconCommand = new AsyncRelayCommand(ChangeIconAsync);
        ReverseCommand = new RelayCommand(() => Editor?.ReverseConnectors(), () => Editor?.SelectedConnectors.Count > 0);
        Uml = new UmlInspectorViewModel(_active);

        Colors = [.. Enum.GetValues<ShapeColor>().Select(color =>
            new ColorSwatchViewModel(color, new RelayCommand(() => Editor?.SetColor(color))))];

        _active.CurrentChanged += (_, _) => Refresh();
        _active.StateChanged += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>Gets a value indicating whether anything is selected.</summary>
    public bool HasSelection { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether exactly one shape, and nothing else, is selected.</summary>
    public bool IsSingleShape { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether several elements are selected.</summary>
    public bool IsMultipleShapes { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets what is selected, e.g. <c>Rectangle</c>, <c>3 shapes</c> or <c>No selection</c>.</summary>
    public string Heading { get; private set => SetProperty(ref field, value); } = "No selection";

    /// <summary>Gets the Arrange commands.</summary>
    public ArrangeCommandsViewModel Arrange { get; }

    /// <summary>Gets the UML section, shown for a single selected classifier.</summary>
    public UmlInspectorViewModel Uml { get; }

    /// <summary>Gets a value indicating whether shapes are selected, so the Pinned box shows.</summary>
    public bool HasShapes { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether every selected shape is pinned.</summary>
    public bool IsPinned { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether the Geometry section shows: the selection is shapes only.</summary>
    public bool IsGeometryVisible { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether the selected shapes' geometry can be edited: one of them is not pinned.</summary>
    public bool IsGeometryEditable { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether the single shape is an icon.</summary>
    public bool ShowIcon { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets the single icon's name.</summary>
    public string? IconName { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets the weights an icon can take.</summary>
    public IReadOnlyList<IconWeight> IconWeights { get; } = Enum.GetValues<IconWeight>();

    /// <summary>Gets <em>Change…</em>: picks another icon for the single icon shape.</summary>
    public AsyncRelayCommand ChangeIconCommand { get; }

    /// <summary>Gets or sets the single icon's weight.</summary>
    public IconWeight? IconWeight
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            if (value is { } weight && SingleShape is IconShape icon && Editor is { } editor)
            {
                editor.SetIcon(icon.Id, icon.Icon, weight);
            }

            Refresh();
            OnPropertyChanged();
        }
    }

    /// <summary>Gets the palette colours.</summary>
    public IReadOnlyList<ColorSwatchViewModel> Colors { get; }

    /// <summary>
    /// Gets a value indicating whether only connectors are selected.
    /// </summary>
    public bool IsConnectorSelection { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether exactly one connector, and nothing else, is selected.
    /// </summary>
    public bool IsSingleConnector { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the connector kinds offered.
    /// </summary>
    public IReadOnlyList<ConnectorTemplate> ConnectorKinds => ConnectorCatalog.All;

    /// <summary>
    /// Gets or sets the kind of the selected connectors; <see langword="null"/> when they differ.
    /// Setting it changes them all.
    /// </summary>
    public ConnectorTemplate? ConnectorKind
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            if (value is not null && Editor is { } editor)
            {
                editor.SetConnectorKind(value.Kind);
            }

            Refresh();
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the selected connectors are curves. Setting it to
    /// <see langword="true"/> makes them all curves.
    /// </summary>
    public bool IsBezier
    {
        get;
        set => SetRouting(value, ConnectorRouting.Bezier, ref field);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the selected connectors are straight lines. Setting it
    /// to <see langword="true"/> makes them all straight.
    /// </summary>
    public bool IsStraight
    {
        get;
        set => SetRouting(value, ConnectorRouting.Straight, ref field);
    }

    /// <summary>
    /// Gets or sets the middle label of the selected connector.
    /// </summary>
    public string? Label
    {
        get;
        set => SetLabel(value, text => (text, null, null), ref field);
    }

    /// <summary>
    /// Gets or sets the label at the selected connector's source.
    /// </summary>
    public string? SourceLabel
    {
        get;
        set => SetLabel(value, text => (null, text, null), ref field);
    }

    /// <summary>
    /// Gets or sets the label at the selected connector's target.
    /// </summary>
    public string? TargetLabel
    {
        get;
        set => SetLabel(value, text => (null, null, text), ref field);
    }

    /// <summary>
    /// Gets the command that turns the selected connectors round.
    /// </summary>
    public RelayCommand ReverseCommand { get; }

    /// <summary>Gets a value indicating whether the single shape has a text.</summary>
    public bool ShowText { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether the font fields show: the selection is shapes only, each a
    /// geometric shape or a UML classifier.
    /// </summary>
    public bool ShowFont { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets the font families offered: the default font first, then the installed ones. Read when first
    /// asked for.
    /// </summary>
    public IReadOnlyList<FontFamilyChoice> FontFamilies => field ??= [FontFamilyChoice.Default, .. _fonts.Families.Select(FontFamilyChoice.Of)];

    /// <summary>Gets or sets the selected shapes' font size; <see langword="null"/> when they differ.</summary>
    public double? FontSize
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            // Hidden fields — a selection holding anything without a text font — change nothing.
            if (value is { } size && ShowFont && Editor is { } editor)
            {
                editor.SetFontSize(size);
            }

            Refresh();
            OnPropertyChanged();
        }
    }

    /// <summary>Gets or sets the selected shapes' font family; <see langword="null"/> when they differ.</summary>
    public FontFamilyChoice? FontFamily
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            if (value is not null && ShowFont && Editor is { } editor)
            {
                editor.SetFontFamily(value.Name);
            }

            Refresh();
            OnPropertyChanged();
        }
    }

    /// <summary>Gets a value indicating whether a selected shape is a rectangle, so the corner radius shows.</summary>
    public bool ShowCornerRadius { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets or sets the selected shapes' left edge; <see langword="null"/> when they differ.</summary>
    public double? X
    {
        get;
        set => SetGeometry(value, (shape, x) => shape with { X = x }, ref field);
    }

    /// <summary>Gets or sets the selected shapes' top edge; <see langword="null"/> when they differ.</summary>
    public double? Y
    {
        get;
        set => SetGeometry(value, (shape, y) => shape with { Y = y }, ref field);
    }

    /// <summary>Gets or sets the selected shapes' width; <see langword="null"/> when they differ. An icon keeps its proportions.</summary>
    public double? Width
    {
        get;
        set => SetGeometry(value, (shape, width) => IsUniform(shape) ? shape with { Width = width, Height = shape.Height * width / shape.Width } : shape with { Width = width }, ref field);
    }

    /// <summary>Gets or sets the selected shapes' height; <see langword="null"/> when they differ. An icon keeps its proportions.</summary>
    public double? Height
    {
        get;
        set => SetGeometry(value, (shape, height) => IsUniform(shape) ? shape with { Width = shape.Width * height / shape.Height, Height = height } : shape with { Height = height }, ref field);
    }

    /// <summary>Gets or sets the selected shapes' rotation, in degrees; <see langword="null"/> when they differ.</summary>
    public double? Rotation
    {
        get;
        set => SetGeometry(value, (shape, rotation) => shape with { Rotation = rotation }, ref field);
    }

    /// <summary>Gets or sets the selected rectangles' corner radius; <see langword="null"/> when they differ.</summary>
    public double? CornerRadius
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            if (value is { } radius && Editor is { } editor)
            {
                editor.SetCornerRadius(radius);
            }

            Refresh();
            OnPropertyChanged();
        }
    }

    /// <summary>Gets or sets the single shape's text.</summary>
    public string? Text
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            if (value is not null && SingleShape is { } shape && Editor is { } editor)
            {
                editor.SetText(shape.Id, value.Replace("\r\n", "\n", StringComparison.Ordinal));
            }

            Refresh();
            OnPropertyChanged();
        }
    }

    private DiagramEditor? Editor => _active.Current?.Editor;

    private Shape? SingleShape => Editor is { Selection.Count: 1 } editor && editor.SelectedShapes is [{ } shape] ? shape : null;

    private Connector? SingleConnector => Editor is { Selection.Count: 1 } editor && editor.SelectedConnectors is [{ } connector] ? connector : null;

    // The shapes the Geometry section edits: the selected shapes, when nothing else is selected.
    private IReadOnlyList<Shape> GeometryShapes
        => Editor is { } editor && editor.SelectedShapes is { Count: > 0 } shapes && shapes.Count == editor.Selection.Count ? shapes : [];

    /// <summary>
    /// Reads the selection again.
    /// </summary>
    public void Refresh()
    {
        if (_refreshing)
        {
            return;
        }

        _refreshing = true;

        try
        {
            DiagramEditor? editor = Editor;
            int count = editor?.Selection.Count ?? 0;
            Shape? single = SingleShape;

            IReadOnlyList<Shape> shapes = editor?.SelectedShapes ?? [];

            HasSelection = count > 0;
            IReadOnlyList<Connector> connectors = editor?.SelectedConnectors ?? [];
            Connector? singleConnector = SingleConnector;

            // A selection mixing shapes and connectors shows the colour section only.
            HasShapes = shapes.Count > 0 && shapes.Count == count;
            IsPinned = shapes.Count > 0 && shapes.All(shape => shape.Pinned);
            IReadOnlyList<Shape> geometry = HasShapes ? shapes : [];
            IsGeometryVisible = geometry.Count > 0;
            IsGeometryEditable = geometry.Any(shape => !shape.Pinned);
            IsSingleShape = single is not null;
            IsMultipleShapes = HasShapes && count > 1;
            IsConnectorSelection = connectors.Count > 0 && connectors.Count == count;
            IsSingleConnector = singleConnector is not null;
            ConnectorKind = IsConnectorSelection && connectors.Select(connector => connector.Kind).Distinct().ToList() is [{ } kind]
                ? ConnectorCatalog.Find(kind)
                : null;
            IsBezier = IsConnectorSelection && connectors.All(connector => connector.Routing == ConnectorRouting.Bezier);
            IsStraight = IsConnectorSelection && connectors.All(connector => connector.Routing == ConnectorRouting.Straight);
            Label = singleConnector?.Label;
            SourceLabel = singleConnector?.SourceLabel;
            TargetLabel = singleConnector?.TargetLabel;
            ReverseCommand.NotifyCanExecuteChanged();
            Heading = HeadingFor(editor, single, count);

            X = Common(geometry.Select(shape => shape.X));
            Y = Common(geometry.Select(shape => shape.Y));
            Width = Common(geometry.Select(shape => shape.Width));
            Height = Common(geometry.Select(shape => shape.Height));
            Rotation = Common(geometry.Select(shape => shape.Rotation));
            ShowText = single is GeometricShape;
            Text = (single as GeometricShape)?.Text;
            IReadOnlyList<(double Size, string? Family)> fonts = geometry.All(shape => shape is GeometricShape or UmlClassifierShape)
                ? [.. geometry.Select(FontOf)]
                : [];
            ShowFont = fonts.Count > 0;
            FontSize = Common(fonts.Select(font => font.Size));
            FontFamily = fonts.Select(font => font.Family).Distinct().ToList() is [var family] ? FontFamilyChoice.Of(family) : null;
            IReadOnlyList<GeometricShape> rectangles = [.. geometry.OfType<GeometricShape>().Where(shape => shape.Kind == ShapeKind.Rectangle)];
            ShowCornerRadius = rectangles.Count > 0;
            ShowIcon = single is IconShape;
            IconName = (single as IconShape)?.Icon;
            IconWeight = (single as IconShape)?.Weight;
            CornerRadius = Common(rectangles.Select(rectangle => rectangle.CornerRadius));

            foreach (ColorSwatchViewModel swatch in Colors)
            {
                swatch.IsCurrent = editor is not null && count > 0 && AllHave(editor, swatch.Color);
            }
        }
        finally
        {
            _refreshing = false;
        }
    }

    // The text font of a shape that has one: a geometric shape's or a classifier's.
    private static (double Size, string? Family) FontOf(Shape shape) => shape switch
    {
        UmlClassifierShape classifier => (classifier.FontSize, classifier.FontFamily),
        GeometricShape geometric => (geometric.FontSize, geometric.FontFamily),
        _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, "Only geometric shapes and classifiers have a text font."),
    };

    // The value every item has; null when there is none or they differ.
    private static double? Common(IEnumerable<double> values)
    {
        double? common = null;

        foreach (double value in values)
        {
            if (common is { } seen && seen != value)
            {
                return null;
            }

            common = value;
        }

        return common;
    }

    private static bool AllHave(DiagramEditor editor, ShapeColor color)
        => editor.Document.Shapes.Where(shape => editor.Selection.Contains(shape.Id)).All(shape => shape.Color == color)
            && editor.Document.Connectors.Where(connector => editor.Selection.Contains(connector.Id)).All(connector => connector.Color == color);

    private static string HeadingFor(DiagramEditor? editor, Shape? single, int count)
    {
        if (editor is null || count == 0)
        {
            return "No selection";
        }

        if (single is not null)
        {
            return NameOf(single);
        }

        int shapes = editor.SelectedShapes.Count;

        return shapes == count ? string.Create(CultureInfo.InvariantCulture, $"{count} shapes")
            : shapes > 0 ? string.Create(CultureInfo.InvariantCulture, $"{count} elements")
            : count == 1 ? "Connector"
            : string.Create(CultureInfo.InvariantCulture, $"{count} connectors");
    }

    private static string NameOf(Shape shape) => shape switch
    {
        GeometricShape { Kind: ShapeKind.Rectangle, CornerRadius: > 0 } => "Rounded rectangle",
        GeometricShape { Kind: ShapeKind.PredefinedProcess } => "Predefined process",
        GeometricShape geometric => geometric.Kind.ToString(),
        IconShape => "Icon",
        UmlClassifierShape { Kind: UmlClassifierKind.Interface } => "Interface",
        UmlClassifierShape { Kind: UmlClassifierKind.Enumeration } => "Enumeration",
        UmlClassifierShape { IsAbstract: true } => "Abstract class",
        UmlClassifierShape => "Class",
        _ => "Shape",
    };

    // A shape that resizes only proportionally keeps its proportions when one side is typed.
    private static bool IsUniform(Shape shape) => ShapeCapabilities.GetResizeMode(shape) == ResizeMode.Uniform;

    private async Task ChangeIconAsync()
    {
        if (SingleShape is not IconShape icon || await _iconPicker.PickAsync(new IconChoice(icon.Icon, icon.Weight)) is not { } choice)
        {
            return;
        }

        Editor?.SetIcon(icon.Id, choice.Name, choice.Weight);
        Refresh();
    }

    private void SetGeometry(double? value, Func<Shape, double, Shape> update, ref double? field, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (_refreshing)
        {
            SetProperty(ref field, value, name);
            return;
        }

        // An empty field — a value the shapes do not share, left as it is — changes nothing.
        if (value is { } number && double.IsFinite(number) && GeometryShapes is { Count: > 0 } shapes && Editor is { } editor)
        {
            editor.UpdateShapes(shapes.Select(shape => shape.Id), current => update(current, number));
        }

        Refresh();

        // The field the binding just wrote may hold a refused value: read it back either way.
        OnPropertyChanged(name);
    }

    private void SetRouting(bool value, ConnectorRouting routing, ref bool field, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (_refreshing)
        {
            SetProperty(ref field, value, name);
            return;
        }

        // The radio button left also reports false: only the one chosen acts.
        if (value && Editor is { } editor)
        {
            editor.SetConnectorRouting(routing);
        }

        Refresh();
        OnPropertyChanged(name);
    }

    private void SetLabel(
        string? value,
        Func<string, (string? Label, string? Source, string? Target)> labels,
        ref string? field,
        [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (_refreshing)
        {
            SetProperty(ref field, value, name);
            return;
        }

        if (value is not null && SingleConnector is { } connector && Editor is { } editor)
        {
            (string? label, string? source, string? target) = labels(value);
            editor.SetConnectorLabels(connector.Id, label, source, target);
        }

        Refresh();
        OnPropertyChanged(name);
    }
}
