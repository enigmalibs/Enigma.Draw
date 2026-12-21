using System;
using System.Collections.Generic;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// The two variants a diagram is drawn in.
/// </summary>
public enum DiagramThemeKind
{
    /// <summary>Dark shapes on a light canvas.</summary>
    Light,

    /// <summary>Light shapes on a dark canvas.</summary>
    Dark,
}

/// <summary>
/// The colours of one palette entry.
/// </summary>
/// <param name="Fill">The interior.</param>
/// <param name="Stroke">The outline.</param>
/// <param name="Text">The text drawn on the shape.</param>
public readonly record struct ShapeStyle(ColorValue Fill, ColorValue Stroke, ColorValue Text);

/// <summary>
/// The colours a diagram is drawn with in one variant.
/// </summary>
public sealed class DiagramTheme
{
    private readonly IReadOnlyDictionary<ShapeColor, ShapeStyle> _styles;
    private DiagramTheme? _icons;

    private DiagramTheme(
        DiagramThemeKind kind,
        string canvasBackground,
        string gridDot,
        string text,
        string connectorStroke,
        string accent,
        IReadOnlyDictionary<ShapeColor, (string Fill, string Stroke)> palette)
    {
        Kind = kind;
        CanvasBackground = ColorValue.Parse(canvasBackground);
        GridDot = ColorValue.Parse(gridDot);
        Text = ColorValue.Parse(text);
        ConnectorStroke = ColorValue.Parse(connectorStroke);
        Accent = ColorValue.Parse(accent);

        Dictionary<ShapeColor, ShapeStyle> styles = [];
        foreach ((ShapeColor color, (string fill, string stroke)) in palette)
        {
            styles[color] = new ShapeStyle(ColorValue.Parse(fill), ColorValue.Parse(stroke), Text);
        }

        _styles = styles;
    }

    // A copy whose default outline and default connector are drawn in another colour.
    private DiagramTheme(DiagramTheme source, ColorValue ink)
    {
        Kind = source.Kind;
        CanvasBackground = source.CanvasBackground;
        GridDot = source.GridDot;
        Text = source.Text;
        ConnectorStroke = ink;
        Accent = source.Accent;

        Dictionary<ShapeColor, ShapeStyle> styles = new(source._styles);
        styles[ShapeColor.Default] = styles[ShapeColor.Default] with { Stroke = ink };
        _styles = styles;
    }

    /// <summary>
    /// Gets the light variant.
    /// </summary>
    public static DiagramTheme Light { get; } = new(
        DiagramThemeKind.Light,
        canvasBackground: "#F7F8FA",
        gridDot: "#D1D3D8",
        text: "#1E1F22",
        connectorStroke: "#4E5157",
        accent: "#3574F0",
        new Dictionary<ShapeColor, (string, string)>
        {
            [ShapeColor.Default] = ("#FFFFFF", "#6F737A"),
            [ShapeColor.Red] = ("#FAD4D4", "#C75450"),
            [ShapeColor.Orange] = ("#FBE0C8", "#C77D3A"),
            [ShapeColor.Yellow] = ("#FAF0C0", "#B8962E"),
            [ShapeColor.Green] = ("#D5EFD3", "#4E9A54"),
            [ShapeColor.Teal] = ("#CDEDEA", "#3B9A93"),
            [ShapeColor.Blue] = ("#D3E3FB", "#4A7FD6"),
            [ShapeColor.Purple] = ("#E4D8F7", "#8560C4"),
            [ShapeColor.Pink] = ("#F8D6E8", "#C2578F"),
            [ShapeColor.Gray] = ("#E6E8EB", "#7A7E85"),
        });

    /// <summary>
    /// Gets the dark variant.
    /// </summary>
    public static DiagramTheme Dark { get; } = new(
        DiagramThemeKind.Dark,
        canvasBackground: "#1E1F22",
        gridDot: "#393B40",
        text: "#DFE1E5",
        connectorStroke: "#9DA0A8",
        accent: "#3574F0",
        new Dictionary<ShapeColor, (string, string)>
        {
            [ShapeColor.Default] = ("#2B2D30", "#9DA0A8"),
            [ShapeColor.Red] = ("#4A2B2B", "#E08A87"),
            [ShapeColor.Orange] = ("#4A3626", "#E0A36E"),
            [ShapeColor.Yellow] = ("#473F22", "#D9BE62"),
            [ShapeColor.Green] = ("#2A4230", "#7FC987"),
            [ShapeColor.Teal] = ("#23413F", "#6CC7BF"),
            [ShapeColor.Blue] = ("#25364F", "#7AA7F5"),
            [ShapeColor.Purple] = ("#372C4D", "#B195E6"),
            [ShapeColor.Pink] = ("#472A3A", "#E38DBB"),
            [ShapeColor.Gray] = ("#393B40", "#9DA0A8"),
        });

    /// <summary>
    /// Gets which variant this is.
    /// </summary>
    public DiagramThemeKind Kind { get; }

    /// <summary>
    /// Gets the canvas behind the diagram.
    /// </summary>
    public ColorValue CanvasBackground { get; }

    /// <summary>
    /// Gets the colour of the grid's dots.
    /// </summary>
    public ColorValue GridDot { get; }

    /// <summary>
    /// Gets the colour of text, on shapes and on connectors.
    /// </summary>
    public ColorValue Text { get; }

    /// <summary>
    /// Gets the colour of a connector with the default colour.
    /// </summary>
    public ColorValue ConnectorStroke { get; }

    /// <summary>
    /// Gets the selection colour.
    /// </summary>
    public ColorValue Accent { get; }

    /// <summary>
    /// The variant of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The theme.</returns>
    public static DiagramTheme For(DiagramThemeKind kind) => kind == DiagramThemeKind.Dark ? Dark : Light;

    /// <summary>
    /// The variant small previews — the palette's shapes and connectors — are drawn in: the default
    /// outline and the default connector take the text colour, so they read like the other icons
    /// instead of a gray that looks disabled. The other colours are unchanged.
    /// </summary>
    /// <returns>The preview variant of this theme; the same instance on every call.</returns>
    public DiagramTheme ForIcons() => _icons ??= new DiagramTheme(this, Text);

    /// <summary>
    /// The colours of a palette entry; an unknown entry is drawn as <see cref="ShapeColor.Default"/>.
    /// </summary>
    /// <param name="color">The palette entry.</param>
    /// <returns>Its colours.</returns>
    public ShapeStyle Resolve(ShapeColor color)
        => _styles.TryGetValue(color, out ShapeStyle style) ? style : _styles[ShapeColor.Default];

    /// <summary>
    /// The connector colour of a palette entry: its stroke, or <see cref="ConnectorStroke"/> for the default.
    /// </summary>
    /// <param name="color">The palette entry.</param>
    /// <returns>The colour.</returns>
    public ColorValue ConnectorColor(ShapeColor color)
        => color == ShapeColor.Default || !Enum.IsDefined(color) ? ConnectorStroke : Resolve(color).Stroke;
}
