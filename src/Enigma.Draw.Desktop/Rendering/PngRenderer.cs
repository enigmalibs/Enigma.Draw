using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Desktop.Rendering;

/// <summary>
/// Draws a diagram on a bitmap, as the canvas draws it, without grid, selection or handles.
/// </summary>
public sealed class PngRenderer
{
    /// <summary>
    /// Draws a document's content area — <see cref="DiagramExport.ContentBounds"/> — on a new bitmap.
    /// Must run on the UI thread.
    /// </summary>
    /// <param name="document">What to draw.</param>
    /// <param name="renderer">Draws it.</param>
    /// <param name="theme">The colours.</param>
    /// <param name="measurer">Measures the labels, for the area.</param>
    /// <param name="includeBackground">Whether the canvas colour fills the image; else it is transparent.</param>
    /// <param name="scale">Pixels per diagram unit; the bitmap's DPI is 96 × the scale.</param>
    /// <returns>The bitmap, <c>ceil(area × scale)</c> pixels; <see langword="null"/> when there is nothing to draw.</returns>
    public RenderTargetBitmap? Render(DiagramDocument document, DiagramRenderer renderer, DiagramTheme theme, ITextMeasurer measurer, bool includeBackground, double scale)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(measurer);

        if (DiagramExport.ContentBounds(document, measurer) is not { } bounds)
        {
            return null;
        }

        (int width, int height) = PngSizing.PixelSize(bounds.Size, scale);
        RenderTargetBitmap bitmap = new(new PixelSize(width, height), new Vector(96 * scale, 96 * scale));

        using (DrawingContext context = bitmap.CreateDrawingContext())
        {
            if (includeBackground)
            {
                context.FillRectangle(AvaloniaDrawingSurface.BrushOf(theme.CanvasBackground), new Rect(0, 0, width / scale, height / scale));
            }

            using (context.PushTransform(Matrix.CreateTranslation(-bounds.X, -bounds.Y)))
            {
                renderer.Render(document, new AvaloniaDrawingSurface(context), theme);
            }
        }

        return bitmap;
    }
}
