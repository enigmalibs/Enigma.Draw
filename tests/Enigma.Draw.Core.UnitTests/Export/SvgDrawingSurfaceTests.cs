using System.Text;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Export;

public sealed class SvgDrawingSurfaceTests
{
    private static readonly ColorValue Red = new(255, 255, 0, 0);
    private static readonly PathData Line = new([new PathSegment(PathVerb.MoveTo, new Point2D(0, 0)), new PathSegment(PathVerb.LineTo, new Point2D(10.005, 5))]);

    private readonly StringBuilder _svg = new();
    private readonly SvgDrawingSurface _surface;

    public SvgDrawingSurfaceTests() => _surface = new SvgDrawingSurface(_svg, depth: 0);

    [Fact]
    public void APath_HasItsFillAndStroke()
    {
        _surface.DrawPath(Line, Red, new Stroke(new ColorValue(255, 0, 0, 255), 1.5));

        Assert.Equal(
            "<path d=\"M 0 0 L 10.01 5\" fill=\"#FF0000\" stroke=\"#0000FF\" stroke-width=\"1.5\" stroke-linejoin=\"round\"/>\n",
            _svg.ToString());
    }

    [Fact]
    public void NoFill_IsNone_AndNoStroke_IsLeftOut()
    {
        _surface.DrawPath(Line, null, new Stroke(Red, 2));
        _surface.DrawPath(Line, Red, null);

        Assert.Equal(
            "<path d=\"M 0 0 L 10.01 5\" fill=\"none\" stroke=\"#FF0000\" stroke-width=\"2\" stroke-linejoin=\"round\"/>\n"
            + "<path d=\"M 0 0 L 10.01 5\" fill=\"#FF0000\"/>\n",
            _svg.ToString());
    }

    [Theory]
    [InlineData(StrokeDash.Dashed, " stroke-dasharray=\"8 5\"")]
    [InlineData(StrokeDash.Dotted, " stroke-linecap=\"round\" stroke-dasharray=\"2 4\"")]
    public void Dashes_AreInWorldUnits(StrokeDash dash, string expected)
    {
        _surface.DrawPath(Line, null, new Stroke(Red, 2, dash));

        Assert.EndsWith($"stroke-linejoin=\"round\"{expected}/>\n", _svg.ToString(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void ATranslucentColour_HasItsOpacityApart()
    {
        _surface.DrawPath(Line, new ColorValue(128, 0, 255, 0), new Stroke(new ColorValue(64, 0, 0, 0), 1));

        Assert.Contains("fill=\"#00FF00\" fill-opacity=\"0.5\"", _svg.ToString(), System.StringComparison.Ordinal);
        Assert.Contains("stroke=\"#000000\" stroke-opacity=\"0.25\"", _svg.ToString(), System.StringComparison.Ordinal);
    }

    [Fact]
    public void AnIcon_IsAFilledPath_WithItsOpacity()
    {
        _surface.DrawSvgPath("M0 0L1 1", Red, 1);
        _surface.DrawSvgPath("M0 0L1 1", Red, 0.4);

        Assert.Equal("<path d=\"M0 0L1 1\" fill=\"#FF0000\"/>\n<path d=\"M0 0L1 1\" fill=\"#FF0000\" fill-opacity=\"0.4\"/>\n", _svg.ToString());
    }

    [Fact]
    public void Text_SitsOnItsBaseline_Escaped_WithItsStyle()
    {
        _surface.DrawText(new TextLine("a < b & \"c\" > d", new Point2D(10, 20), 12.5), new TextStyle(13, Bold: true, Italic: true, Underline: true), Red);

        Assert.Equal(
            "<text x=\"10\" y=\"32.5\" font-family=\"Inter, 'Segoe UI', Helvetica, Arial, sans-serif\" font-size=\"13\" font-weight=\"700\" "
            + "font-style=\"italic\" text-decoration=\"underline\" fill=\"#FF0000\" xml:space=\"preserve\">a &lt; b &amp; &quot;c&quot; &gt; d</text>\n",
            _svg.ToString());
    }

    [Fact]
    public void Transforms_NestAsGroups()
    {
        _surface.PushTransform(new Matrix2D(1, 0, 0, 1, 5, 6));
        _surface.PushTransform(Matrix2D.CreateRotation(90, new Point2D(0, 0)));
        _surface.DrawPath(Line, Red, null);
        _surface.PopTransform();
        _surface.PopTransform();

        Assert.Equal(
            "<g transform=\"matrix(1 0 0 1 5 6)\">\n"
            + "  <g transform=\"matrix(0 1 -1 0 0 0)\">\n"
            + "    <path d=\"M 0 0 L 10.01 5\" fill=\"#FF0000\"/>\n"
            + "  </g>\n"
            + "</g>\n",
            _svg.ToString());
    }

    [Fact]
    public void Escape_LeavesPlainTextAlone()
    {
        Assert.Equal("plain", SvgDrawingSurface.Escape("plain"));
        Assert.Equal("&amp;amp;", SvgDrawingSurface.Escape("&amp;"));
    }

    [Fact]
    public void AFontFamily_GoesQuotedAheadOfTheDefaultStack()
    {
        _surface.DrawText(new TextLine("Hi", new Point2D(0, 0), 10), new TextStyle(24, FontFamily: "O'Neil & Sons"), Red);

        Assert.Contains(
            "font-family=\"'O\\'Neil &amp; Sons', Inter, 'Segoe UI', Helvetica, Arial, sans-serif\" font-size=\"24\"",
            _svg.ToString(),
            System.StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a\u000Bb\u0000c\u001F\uFFFE", "abc")]
    [InlineData("tab\tline\nend", "tab\tline\nend")]
    [InlineData("\U0001F600 é", "\U0001F600 é")]
    public void Escape_LeavesOutWhatXmlDoesNotAllow(string text, string expected)
        => Assert.Equal(expected, SvgDrawingSurface.Escape(text));

    // Not theory data: an attribute cannot hold half a surrogate pair.
    [Fact]
    public void Escape_LeavesOutHalfASurrogatePair()
        => Assert.Equal(" alone ", SvgDrawingSurface.Escape("\uD83D alone \uDE00"));
}
