using System.Collections.Generic;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.UnitTests.Rendering;

/// <summary>
/// A drawing surface that lists the calls it receives.
/// </summary>
internal sealed class RecordingSurface : IDrawingSurface
{
    public List<object> Calls { get; } = [];

    public void PushTransform(Matrix2D transform) => Calls.Add(new Push(transform));

    public void PopTransform() => Calls.Add(new Pop());

    public void DrawPath(PathData path, ColorValue? fill, Stroke? stroke) => Calls.Add(new PathCall(path, fill, stroke));

    public void DrawSvgPath(string svgPathData, ColorValue fill, double opacity) => Calls.Add(new SvgCall(svgPathData, fill, opacity));

    public void DrawText(TextLine line, TextStyle style, ColorValue color) => Calls.Add(new TextCall(line, style, color));

    internal sealed record Push(Matrix2D Transform);

    internal sealed record Pop;

    internal sealed record PathCall(PathData Path, ColorValue? Fill, Stroke? Stroke);

    internal sealed record SvgCall(string Data, ColorValue Fill, double Opacity);

    internal sealed record TextCall(TextLine Line, TextStyle Style, ColorValue Color);
}
