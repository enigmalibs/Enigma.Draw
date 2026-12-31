using System;
using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Export;

/// <summary>
/// Keeps a PNG export within a size every platform can allocate and decode.
/// </summary>
public static class PngSizing
{
    /// <summary>The longest side of an exported image, in pixels.</summary>
    public const int MaxSide = 16_384;

    /// <summary>The most pixels an exported image has.</summary>
    public const long MaxPixels = 64_000_000;

    /// <summary>
    /// The scale to export at.
    /// </summary>
    /// <param name="content">The size of the area exported, in diagram units.</param>
    /// <param name="requestedScale">The scale asked for.</param>
    /// <returns>
    /// The scale asked for when the image fits the limits; otherwise the largest one that does, to the
    /// hundredth, or to the ten-thousandth when it is below a hundredth.
    /// </returns>
    public static double Fit(Size2D content, double requestedScale)
    {
        if (requestedScale <= 0 || !double.IsFinite(requestedScale))
        {
            throw new ArgumentOutOfRangeException(nameof(requestedScale), requestedScale, "The scale must be a positive number.");
        }

        if (Fits(content, requestedScale))
        {
            return requestedScale;
        }

        double largest = Math.Min(requestedScale, Math.Min(MaxSide / content.Width, MaxSide / content.Height));
        largest = Math.Min(largest, Math.Sqrt(MaxPixels / (content.Width * content.Height)));

        // A scale of 0 gives no image: a very wide diagram needs more decimals.
        double scale = 0;

        for (int decimals = 2; scale <= 0; decimals += 2)
        {
            scale = RoundDown(content, largest, decimals);
        }

        return scale;
    }

    /// <summary>
    /// The size of the image at a scale.
    /// </summary>
    /// <param name="content">The size of the area exported, in diagram units.</param>
    /// <param name="scale">The scale.</param>
    /// <returns>The pixel width and height, rounded up; at least one pixel.</returns>
    public static (int Width, int Height) PixelSize(Size2D content, double scale)
        => (Math.Max(1, (int)Math.Ceiling(content.Width * scale)), Math.Max(1, (int)Math.Ceiling(content.Height * scale)));

    private static double RoundDown(Size2D content, double largest, int decimals)
    {
        double parts = Math.Pow(10, decimals);
        double scale = Math.Floor(largest * parts) / parts;

        // The pixel sizes are rounded up: step down until they fit too.
        while (scale > 0 && !Fits(content, scale))
        {
            scale = Math.Round(scale - (1 / parts), decimals);
        }

        return scale;
    }

    private static bool Fits(Size2D content, double scale)
    {
        double width = Math.Ceiling(content.Width * scale);
        double height = Math.Ceiling(content.Height * scale);

        return width <= MaxSide && height <= MaxSide && width * height <= MaxPixels;
    }
}
