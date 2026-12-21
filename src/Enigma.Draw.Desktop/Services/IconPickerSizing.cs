using Avalonia;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// How big the icon picker is: a share of the window, so a large window shows more icons at once.
/// </summary>
internal static class IconPickerSizing
{
    /// <summary>The share of the window's width and height the picker takes.</summary>
    public const double Fraction = 0.75;

    /// <summary>
    /// The picker's size in a window of a given size: <see cref="Fraction"/> of each side, in whole
    /// pixels, and never under the dialog's minimums.
    /// </summary>
    /// <param name="window">The window's client size.</param>
    /// <param name="minWidth">The dialog's minimum width.</param>
    /// <param name="minHeight">The dialog's minimum height.</param>
    /// <returns>The width and height to give the dialog.</returns>
    public static Size DialogSize(Size window, double minWidth, double minHeight)
        => new(
            Floor(window.Width * Fraction, minWidth),
            Floor(window.Height * Fraction, minHeight));

    private static double Floor(double length, double min)
    {
        double floor = double.IsFinite(min) ? min : 0;

        return double.IsFinite(length) ? System.Math.Max(System.Math.Floor(length), floor) : floor;
    }
}
