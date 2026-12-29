using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class DiagramRendererTests
{
    private static readonly DiagramRenderer Renderer = new(ApproximateTextMeasurer.Instance);

    private static DiagramDocument With(params Shape[] shapes) => DiagramDocument.Empty with { Shapes = [.. shapes] };

    private static RecordingSurface Render(DiagramDocument document, Rect2D? visible = null)
    {
        RecordingSurface surface = new();
        Renderer.Render(document, surface, DiagramTheme.Light, visible);

        return surface;
    }

    [Fact]
    public void EachShape_IsOnePushPopPair_InListOrder()
    {
        RecordingSurface surface = Render(With(
            new GeometricShape { Id = "a", X = 10 },
            new GeometricShape { Id = "b", X = 20 }));

        RecordingSurface.Push[] pushes = [.. surface.Calls.OfType<RecordingSurface.Push>()];
        Assert.Equal(2, pushes.Length);
        Assert.Equal(2, surface.Calls.OfType<RecordingSurface.Pop>().Count());
        Assert.Equal(10, pushes[0].Transform.OffsetX);
        Assert.Equal(20, pushes[1].Transform.OffsetX);
        Assert.IsType<RecordingSurface.Pop>(surface.Calls[^1]);
    }

    [Fact]
    public void AShape_IsFilledAndStrokedInItsColours()
    {
        RecordingSurface surface = Render(With(new GeometricShape { Id = "a", Color = ShapeColor.Red }));

        RecordingSurface.PathCall outline = surface.Calls.OfType<RecordingSurface.PathCall>().First();
        ShapeStyle red = DiagramTheme.Light.Resolve(ShapeColor.Red);
        Assert.Equal(red.Fill, outline.Fill);
        Assert.Equal(new Stroke(red.Stroke, 1.5), outline.Stroke);
    }

    [Fact]
    public void ATextShape_DrawsNoPath_AndItsColourTintsTheText()
    {
        RecordingSurface surface = Render(With(new GeometricShape { Id = "a", Kind = ShapeKind.Text, Text = "Hi", Color = ShapeColor.Blue }));

        Assert.Empty(surface.Calls.OfType<RecordingSurface.PathCall>());
        Assert.Equal(DiagramTheme.Light.Resolve(ShapeColor.Blue).Stroke, surface.Calls.OfType<RecordingSurface.TextCall>().Single().Color);
    }

    [Fact]
    public void ShapesOutsideTheVisibleWorld_AreSkipped()
    {
        RecordingSurface surface = Render(
            With(new GeometricShape { Id = "in", X = 0 }, new GeometricShape { Id = "out", X = 5000 }),
            new Rect2D(0, 0, 800, 600));

        Assert.Single(surface.Calls.OfType<RecordingSurface.Push>());
    }

    [Fact]
    public void TheText_IsCentredInTheShape()
    {
        // 120 × 60, size 13: "ab" is 15.6 wide and 18.2 tall.
        RecordingSurface surface = Render(With(new GeometricShape { Id = "a", Text = "ab" }));

        RecordingSurface.TextCall text = surface.Calls.OfType<RecordingSurface.TextCall>().Single();
        Assert.Equal((120 - 15.6) / 2, text.Line.Origin.X, 9);
        Assert.Equal((60 - 18.2) / 2, text.Line.Origin.Y, 9);
        Assert.Equal(13, text.Style.FontSize);
        Assert.Equal(DiagramTheme.Light.Text, text.Color);
    }

    [Fact]
    public void TheLinesOfABlock_AreStackedAndCentredAsAWhole()
    {
        RecordingSurface surface = Render(With(new GeometricShape { Id = "a", Text = "one\ntwo" }));

        RecordingSurface.TextCall[] lines = [.. surface.Calls.OfType<RecordingSurface.TextCall>()];
        Assert.Equal(2, lines.Length);
        Assert.Equal((60 - (2 * 18.2)) / 2, lines[0].Line.Origin.Y, 9);
        Assert.Equal(lines[0].Line.Origin.Y + 18.2, lines[1].Line.Origin.Y, 9);
    }

    [Fact]
    public void DetailsAreStrokedWithoutFill()
    {
        RecordingSurface surface = Render(With(new GeometricShape { Id = "a", Kind = ShapeKind.Note }));

        RecordingSurface.PathCall[] paths = [.. surface.Calls.OfType<RecordingSurface.PathCall>()];
        Assert.Equal(2, paths.Length);
        Assert.Null(paths[1].Fill);
        Assert.NotNull(paths[1].Stroke);
    }

    [Fact]
    public void AShapesText_IsSetInItsSizeAndFamily()
    {
        RecordingSurface surface = Render(With(new GeometricShape { Id = "a", Text = "Hi", FontSize = 24, FontFamily = "DejaVu Serif" }));

        RecordingSurface.TextCall text = Assert.Single(surface.Calls.OfType<RecordingSurface.TextCall>());
        Assert.Equal(new TextStyle(24, FontFamily: "DejaVu Serif"), text.Style);
    }

    [Fact]
    public void ABiggerFont_WrapsIntoMoreLines()
    {
        GeometricShape shape = new() { Id = "a", Width = 120, Height = 200, Text = "one two three four" };

        int small = Render(With(shape)).Calls.OfType<RecordingSurface.TextCall>().Count();
        int big = Render(With(shape with { FontSize = 40 })).Calls.OfType<RecordingSurface.TextCall>().Count();

        Assert.True(big > small, $"{big} lines at 40 should be more than {small} at 13.");
    }

    [Fact]
    public void TheStrokeThickness_ReachesEveryLine()
    {
        DiagramRenderer thick = new(ApproximateTextMeasurer.Instance) { StrokeThickness = 3 };
        DiagramDocument document = With(
            new GeometricShape { Id = "a", Kind = ShapeKind.Cylinder },
            new UmlClassifierShape { Id = "u", X = 300 }) with
        {
            Connectors = [new Connector { Id = "c", Kind = ConnectorKind.Arrow, Source = ConnectorEnd.Free(new Point2D(0, 200)), Target = ConnectorEnd.Free(new Point2D(100, 200)) }],
        };
        RecordingSurface surface = new();

        thick.Render(document, surface, DiagramTheme.Light);

        double[] widths = [.. surface.Calls.OfType<RecordingSurface.PathCall>().Where(path => path.Stroke is not null).Select(path => path.Stroke!.Value.Thickness)];
        Assert.Equal(3, Renderer.StrokeThickness * 2);
        Assert.Contains(1.5, widths);
        Assert.All(widths, width => Assert.True(width is 3 or 1.5, $"Unexpected width {width}."));
        Assert.True(widths.Count(width => width == 3) >= 4, "Outline, cylinder lid, classifier box, connector line and cap.");
    }
}
