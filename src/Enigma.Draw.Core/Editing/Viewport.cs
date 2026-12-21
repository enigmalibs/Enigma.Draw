using System;
using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The part of a diagram's world a canvas shows: a zoom and the world point at its top-left corner.
/// </summary>
public sealed class Viewport
{
    /// <summary>The smallest zoom, 10 %.</summary>
    public const double MinZoom = 0.1;

    /// <summary>The largest zoom, 800 %.</summary>
    public const double MaxZoom = 8.0;

    /// <summary>The factor of one zoom step.</summary>
    public const double ZoomStep = 1.25;

    /// <summary>
    /// Raised when the zoom, the pan or the size changes.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets the zoom: screen pixels per world unit.
    /// </summary>
    public double Zoom { get; private set; } = 1;

    /// <summary>
    /// Gets the world point at the viewport's top-left corner.
    /// </summary>
    public Point2D Pan { get; private set; }

    /// <summary>
    /// Gets or sets the size of the screen area, which the canvas sets.
    /// </summary>
    public Size2D Size
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// Gets the part of the world on screen.
    /// </summary>
    public Rect2D VisibleWorld => new(Pan.X, Pan.Y, Size.Width / Zoom, Size.Height / Zoom);

    /// <summary>
    /// Gets the transform from world to screen coordinates.
    /// </summary>
    public Matrix2D WorldToScreen => Matrix2D.CreateTranslation(-Pan.X, -Pan.Y) * Matrix2D.CreateScale(Zoom, Zoom);

    private Point2D ScreenCenter => new(Size.Width / 2, Size.Height / 2);

    /// <summary>
    /// The world point under a screen point.
    /// </summary>
    /// <param name="screen">The screen point.</param>
    /// <returns>The world point.</returns>
    public Point2D ToWorld(Point2D screen) => (screen / Zoom) + Pan;

    /// <summary>
    /// The screen point of a world point.
    /// </summary>
    /// <param name="world">The world point.</param>
    /// <returns>The screen point.</returns>
    public Point2D ToScreen(Point2D world) => (world - Pan) * Zoom;

    /// <summary>
    /// Moves the view so the content follows a drag of the given screen distance.
    /// </summary>
    /// <param name="screenDx">The horizontal distance, in pixels.</param>
    /// <param name="screenDy">The vertical distance, in pixels.</param>
    public void PanBy(double screenDx, double screenDy)
    {
        if (screenDx == 0 && screenDy == 0)
        {
            return;
        }

        Set(Zoom, Pan - (new Point2D(screenDx, screenDy) / Zoom));
    }

    /// <summary>
    /// Zooms, keeping the world point under a screen point where it is.
    /// </summary>
    /// <param name="screenAnchor">The screen point that stays put.</param>
    /// <param name="zoom">The new zoom, clamped to <see cref="MinZoom"/>–<see cref="MaxZoom"/>.</param>
    public void ZoomAt(Point2D screenAnchor, double zoom)
    {
        if (double.IsNaN(zoom))
        {
            return;
        }

        double clamped = Math.Clamp(zoom, MinZoom, MaxZoom);
        Point2D anchor = ToWorld(screenAnchor);

        Set(clamped, anchor - (screenAnchor / clamped));
    }

    /// <summary>
    /// Zooms about the viewport's centre.
    /// </summary>
    /// <param name="zoom">The new zoom, clamped.</param>
    public void ZoomTo(double zoom) => ZoomAt(ScreenCenter, zoom);

    /// <summary>
    /// Zooms in one step about the centre.
    /// </summary>
    public void ZoomIn() => ZoomTo(Snap(Zoom * ZoomStep));

    /// <summary>
    /// Zooms out one step about the centre.
    /// </summary>
    public void ZoomOut() => ZoomTo(Snap(Zoom / ZoomStep));

    /// <summary>
    /// Returns to 100 % about the centre.
    /// </summary>
    public void ResetZoom() => ZoomTo(1);

    /// <summary>
    /// Puts the world origin at the top-left corner, keeping the zoom.
    /// </summary>
    public void GoToOrigin() => Set(Zoom, default);

    /// <summary>
    /// Shows all of a world rectangle, centred, at the largest zoom up to 100 % that fits it.
    /// </summary>
    /// <param name="content">The rectangle.</param>
    /// <param name="margin">The room kept around it, in screen pixels.</param>
    public void ZoomToFit(Rect2D content, double margin = 40)
    {
        if (Size.Width <= 0 || Size.Height <= 0)
        {
            return;
        }

        double availableWidth = Math.Max(1, Size.Width - (2 * margin));
        double availableHeight = Math.Max(1, Size.Height - (2 * margin));
        double zoom = Math.Min(
            1,
            Math.Min(
                content.Width > 0 ? availableWidth / content.Width : double.PositiveInfinity,
                content.Height > 0 ? availableHeight / content.Height : double.PositiveInfinity));
        zoom = Math.Clamp(zoom, MinZoom, 1);

        Set(zoom, content.Center - (ScreenCenter / zoom));
    }

    // Repeated steps drift: a value within a hair of a round one becomes it, so 100 % stays 100 %.
    private static double Snap(double zoom)
    {
        double rounded = Math.Round(zoom, 6);

        return Math.Abs(rounded - zoom) < 1e-9 ? rounded : zoom;
    }

    private void Set(double zoom, Point2D pan)
    {
        if (zoom == Zoom && pan == Pan)
        {
            return;
        }

        Zoom = zoom;
        Pan = pan;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
