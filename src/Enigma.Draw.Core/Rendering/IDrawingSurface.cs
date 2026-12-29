using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// Where a diagram is drawn: the screen, a bitmap or an SVG document. The renderer describes the diagram
/// as calls on this interface, so every output draws the same thing.
/// </summary>
public interface IDrawingSurface
{
    /// <summary>
    /// Applies a transform to everything drawn until the matching <see cref="PopTransform"/>: the
    /// coordinates given go through it first, then through the transforms already pushed.
    /// </summary>
    /// <param name="transform">The transform.</param>
    void PushTransform(Matrix2D transform);

    /// <summary>
    /// Removes the last transform pushed.
    /// </summary>
    void PopTransform();

    /// <summary>
    /// Fills and/or strokes a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="fill">The fill, or <see langword="null"/> for none.</param>
    /// <param name="stroke">The outline, or <see langword="null"/> for none.</param>
    void DrawPath(PathData path, ColorValue? fill, Stroke? stroke);

    /// <summary>
    /// Fills a path given as SVG path data (an icon glyph).
    /// </summary>
    /// <param name="svgPathData">The path data.</param>
    /// <param name="fill">The fill.</param>
    /// <param name="opacity">The opacity, from 0 to 1.</param>
    void DrawSvgPath(string svgPathData, ColorValue fill, double opacity);

    /// <summary>
    /// Draws one line of text.
    /// </summary>
    /// <param name="line">The text and where its line box starts.</param>
    /// <param name="style">How it is set.</param>
    /// <param name="color">Its colour.</param>
    void DrawText(TextLine line, TextStyle style, ColorValue color);
}
