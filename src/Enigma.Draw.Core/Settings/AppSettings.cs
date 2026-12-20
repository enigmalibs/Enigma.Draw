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
}
