using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Enigma.Draw.Core.Settings;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The settings page: one card per category, in a centred column.
/// </summary>
/// <remarks>
/// The page takes the keyboard itself when it is shown, so no key reaches the hidden canvas and none changes a setting by
/// landing on a control; Tab then walks its controls. Esc back to the diagrams is the window's.
/// </remarks>
public partial class SettingsPageView : UserControl
{
    /// <summary>
    /// What a theme reads as in its dropdown.
    /// </summary>
    public static readonly IValueConverter ThemeText = new FuncValueConverter<AppTheme, string>(theme => theme switch
    {
        AppTheme.System => "Follow the system",
        AppTheme.Light => "Light",
        AppTheme.Dark => "Dark",
        _ => theme.ToString(),
    });

    /// <summary>
    /// What a place of the menu bar reads as in its dropdown.
    /// </summary>
    public static readonly IValueConverter MenuBarPlacementText = new FuncValueConverter<MenuBarPlacement, string>(placement => placement switch
    {
        MenuBarPlacement.BelowTitleBar => "Below the title bar",
        MenuBarPlacement.InTitleBar => "In the title bar",
        _ => placement.ToString(),
    });

    /// <summary>
    /// What a side of the navigation bar reads as in its dropdown.
    /// </summary>
    public static readonly IValueConverter NavigationBarSideText = new FuncValueConverter<NavigationBarSide, string>(side => side switch
    {
        NavigationBarSide.Left => "Left",
        NavigationBarSide.Right => "Right",
        NavigationBarSide.Top => "Top",
        NavigationBarSide.Bottom => "Bottom",
        _ => side.ToString(),
    });

    /// <summary>
    /// What a way of drawing the navigation bar's entries reads as in its dropdown.
    /// </summary>
    public static readonly IValueConverter NavigationBarDisplayText = new FuncValueConverter<NavigationBarDisplay, string>(display => display switch
    {
        NavigationBarDisplay.SmallIcon => "Small icons",
        NavigationBarDisplay.SmallIconAndTitle => "Small icons and titles",
        NavigationBarDisplay.LargeIcon => "Large icons",
        NavigationBarDisplay.LargeIconAndTitle => "Large icons and titles",
        _ => display.ToString(),
    });

    /// <summary>
    /// What a radius of the window's corners reads as in its dropdown.
    /// </summary>
    public static readonly IValueConverter CornerRadiusText = new FuncValueConverter<int, string>(
        radius => radius == 0 ? "Square" : string.Create(CultureInfo.InvariantCulture, $"{radius} px"));

    /// <summary>
    /// What a PNG scale reads as in its dropdown.
    /// </summary>
    public static readonly IValueConverter ExportScaleText
        = new FuncValueConverter<int, string>(scale => string.Create(CultureInfo.InvariantCulture, $"{scale}×"));

    /// <summary>
    /// What an export's background reads as in its dropdown.
    /// </summary>
    public static readonly IValueConverter ExportBackgroundText = new FuncValueConverter<ExportBackground, string>(background => background switch
    {
        ExportBackground.Solid => "Solid",
        ExportBackground.Transparent => "Transparent",
        _ => background.ToString(),
    });

    /// <summary>
    /// What an export's colours read as in their dropdown.
    /// </summary>
    public static readonly IValueConverter ExportThemeText = new FuncValueConverter<ExportTheme, string>(theme => theme switch
    {
        ExportTheme.SameAsApp => "Same as the application",
        ExportTheme.Light => "Light",
        ExportTheme.Dark => "Dark",
        _ => theme.ToString(),
    });

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPageView"/> class.
    /// </summary>
    public SettingsPageView() => InitializeComponent();
}
