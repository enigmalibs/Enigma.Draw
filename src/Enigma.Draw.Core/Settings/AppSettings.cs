using System.ComponentModel.DataAnnotations;

namespace Enigma.Draw.Core.Settings;

/// <summary>
/// The user's preferences, persisted as <c>settings.json</c> in the application-data folder.
/// </summary>
/// <remarks>
/// Every property has a default, so a missing file and a file written by an older version both load:
/// a key that is absent keeps the value set here. Enums are persisted by name.
/// </remarks>
public sealed class AppSettings
{
    /// <summary>The width of the shape palette on a fresh install, in pixels.</summary>
    public const double DefaultPaletteWidth = 208;

    /// <summary>The narrowest the shape palette can be dragged, in pixels.</summary>
    public const double MinPaletteWidth = 160;

    /// <summary>The widest the shape palette can be dragged, in pixels.</summary>
    public const double MaxPaletteWidth = 480;

    /// <summary>The width of the inspector on a fresh install, in pixels.</summary>
    public const double DefaultInspectorWidth = 260;

    /// <summary>The narrowest the inspector can be dragged, in pixels.</summary>
    public const double MinInspectorWidth = 200;

    /// <summary>The widest the inspector can be dragged, in pixels.</summary>
    public const double MaxInspectorWidth = 560;

    /// <summary>
    /// Gets or sets the theme variant the window is painted in.
    /// </summary>
    [EnumDataType(typeof(AppTheme))]
    public AppTheme Theme { get; set; } = AppTheme.System;

    /// <summary>
    /// Gets or sets a value indicating whether the canvas shows its dot grid.
    /// </summary>
    public bool ShowGrid { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the shape palette is shown.
    /// </summary>
    public bool ShowPalette { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the inspector panel is shown.
    /// </summary>
    public bool ShowInspector { get; set; } = true;

    /// <summary>
    /// Gets or sets the width of the shape palette, in pixels. A value outside
    /// [<see cref="MinPaletteWidth"/>, <see cref="MaxPaletteWidth"/>] is clamped where it is used, so a
    /// hand-edited width never costs the other settings.
    /// </summary>
    public double PaletteWidth { get; set; } = DefaultPaletteWidth;

    /// <summary>
    /// Gets or sets the width of the inspector panel, in pixels. A value outside
    /// [<see cref="MinInspectorWidth"/>, <see cref="MaxInspectorWidth"/>] is clamped where it is used.
    /// </summary>
    public double InspectorWidth { get; set; } = DefaultInspectorWidth;

    /// <summary>
    /// Gets or sets a value indicating whether four connection handles appear around the shape under
    /// the pointer, to draw a connector from.
    /// </summary>
    public bool ShowConnectionHandles { get; set; } = true;

    /// <summary>
    /// Gets or sets how many pixels a PNG export has per diagram unit, from 1 to 4.
    /// </summary>
    [Range(1, 4)]
    public int ExportScale { get; set; } = 2;

    /// <summary>
    /// Gets or sets what an export shows behind the diagram.
    /// </summary>
    [EnumDataType(typeof(ExportBackground))]
    public ExportBackground ExportBackground { get; set; } = ExportBackground.Solid;

    /// <summary>
    /// Gets or sets the colours an export is drawn in.
    /// </summary>
    [EnumDataType(typeof(ExportTheme))]
    public ExportTheme ExportTheme { get; set; } = ExportTheme.SameAsApp;
}
