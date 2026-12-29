using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.UnitTests.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class ConnectorRenderingTests
{
    private static readonly DiagramRenderer Renderer = new(ApproximateTextMeasurer.Instance);

    private static RecordingSurface Render(Connector connector)
    {
        RecordingSurface surface = new();
        Renderer.RenderConnector(connector, ConnectorRouteTests.TwoShapes(200), surface, DiagramTheme.Light);

        return surface;
    }

    private static Connector Straight(ConnectorKind kind) => ConnectorRouteTests.AToB(ConnectorRouting.Straight) with { Kind = kind };

    [Fact]
    public void Implementation_IsDashed()
    {
        RecordingSurface.PathCall line = Render(Straight(ConnectorKind.Implementation)).Calls.OfType<RecordingSurface.PathCall>().First();

        Assert.Equal(StrokeDash.Dashed, line.Stroke!.Value.Dash);
        Assert.Null(line.Fill);
        Assert.Equal(DiagramTheme.Light.ConnectorStroke, line.Stroke.Value.Color);
    }

    [Theory]
    [InlineData(ConnectorKind.Line, 0)]
    [InlineData(ConnectorKind.Arrow, 1)]
    [InlineData(ConnectorKind.DoubleArrow, 2)]
    [InlineData(ConnectorKind.Association, 0)]
    [InlineData(ConnectorKind.Inheritance, 1)]
    [InlineData(ConnectorKind.Composition, 1)]
    public void EachKind_DrawsItsCaps(ConnectorKind kind, int caps)
        => Assert.Equal(1 + caps, Render(Straight(kind)).Calls.OfType<RecordingSurface.PathCall>().Count());

    [Fact]
    public void AHollowTriangle_ShortensTheLine_AndIsNotFilled()
    {
        RecordingSurface.PathCall[] paths = [.. Render(Straight(ConnectorKind.Inheritance)).Calls.OfType<RecordingSurface.PathCall>()];

        Assert.Equal(new Point2D(288, 25), paths[0].Path.Segments[^1].Point);
        Assert.Null(paths[1].Fill);
        Assert.Equal(StrokeDash.Solid, paths[1].Stroke!.Value.Dash);
    }

    [Fact]
    public void AFilledDiamond_IsFilledWithTheLinesColour_AtTheSource()
    {
        RecordingSurface.PathCall[] paths = [.. Render(Straight(ConnectorKind.Composition)).Calls.OfType<RecordingSurface.PathCall>()];

        Assert.Equal(new Point2D(116, 25), paths[0].Path.Segments[0].Point);
        Assert.Equal(DiagramTheme.Light.ConnectorStroke, paths[1].Fill);
    }

    [Fact]
    public void AColouredConnector_TakesThePaletteEntrysStroke()
        => Assert.Equal(
            DiagramTheme.Light.Resolve(ShapeColor.Red).Stroke,
            Render(Straight(ConnectorKind.Line) with { Color = ShapeColor.Red }).Calls.OfType<RecordingSurface.PathCall>().First().Stroke!.Value.Color);

    [Fact]
    public void Labels_AreDrawnOnlyWhenSet()
    {
        Assert.Empty(Render(Straight(ConnectorKind.Line)).Calls.OfType<RecordingSurface.TextCall>());

        RecordingSurface surface = Render(Straight(ConnectorKind.Line) with { Label = "owns", SourceLabel = "1", TargetLabel = "0..*" });

        RecordingSurface.TextCall[] texts = [.. surface.Calls.OfType<RecordingSurface.TextCall>()];
        Assert.Equal(["owns", "1", "0..*"], texts.Select(text => text.Line.Text));
        Assert.Contains(surface.Calls.OfType<RecordingSurface.PathCall>(), path => path.Fill == DiagramTheme.Light.CanvasBackground);

        // End labels sit above a left-to-right line.
        Assert.True(texts[1].Line.Origin.Y < 25 - 5);
    }

    [Fact]
    public void TheWholeDocument_DrawsConnectorsAboveShapes()
    {
        RecordingSurface surface = new();
        Renderer.Render(ConnectorRouteTests.TwoShapes(200) with { Connectors = [Straight(ConnectorKind.Arrow)] }, surface, DiagramTheme.Light);

        int lastShapePop = surface.Calls.FindLastIndex(call => call is RecordingSurface.Pop);
        int connectorLine = surface.Calls.FindIndex(call => call is RecordingSurface.PathCall { Fill: null, Stroke: { } stroke } && stroke.Color == DiagramTheme.Light.ConnectorStroke);
        Assert.True(connectorLine > lastShapePop);
    }

    private static readonly ColorValue Highlight = DiagramTheme.Light.Accent;

    private static RecordingSurface RenderAll(ConnectorHighlight? highlight, params Connector[] connectors)
    {
        RecordingSurface surface = new();
        Renderer.Render(ConnectorRouteTests.TwoShapes(200) with { Connectors = [.. connectors] }, surface, DiagramTheme.Light, null, highlight);

        return surface;
    }

    // Where the two shapes end: their second pop.
    private static int ShapesEnd(RecordingSurface surface)
        => surface.Calls.Select((call, index) => (call, index)).Where(item => item.call is RecordingSurface.Pop).Select(item => item.index).ElementAt(1) + 1;

    // The connectors' own paths: those drawn after the two shapes.
    private static RecordingSurface.PathCall[] ConnectorPaths(RecordingSurface surface)
        => [.. surface.Calls.Skip(ShapesEnd(surface)).OfType<RecordingSurface.PathCall>()];

    [Fact]
    public void AHighlightedConnector_DrawsItsLineAndCapsInTheHighlightColour_AndItsLabelsInTheTextColour()
    {
        RecordingSurface surface = RenderAll(
            new ConnectorHighlight(new HashSet<string> { "c" }, Highlight),
            Straight(ConnectorKind.Composition) with { Label = "owns" });

        RecordingSurface.PathCall[] paths = ConnectorPaths(surface);
        Assert.Equal(Highlight, paths[0].Stroke!.Value.Color);
        Assert.Equal(Highlight, paths[1].Fill);
        Assert.Equal(Highlight, paths[1].Stroke!.Value.Color);
        Assert.Equal(DiagramTheme.Light.CanvasBackground, paths[2].Fill);
        Assert.Equal(DiagramTheme.Light.Text, Assert.Single(surface.Calls.OfType<RecordingSurface.TextCall>()).Color);
    }

    [Fact]
    public void AHighlightedDashedConnector_KeepsItsDashes_AndItsShape()
    {
        RecordingSurface plain = RenderAll(null, Straight(ConnectorKind.Implementation));
        RecordingSurface marked = RenderAll(new ConnectorHighlight(new HashSet<string> { "c" }, Highlight), Straight(ConnectorKind.Implementation));

        RecordingSurface.PathCall[] before = ConnectorPaths(plain);
        RecordingSurface.PathCall[] after = ConnectorPaths(marked);
        Assert.Equal(StrokeDash.Dashed, after[0].Stroke!.Value.Dash);
        Assert.Equal(before.Length, after.Length);
        Assert.All(before.Zip(after), pair => Assert.Equal(pair.First.Path.Segments, pair.Second.Path.Segments));
    }

    [Fact]
    public void OnlyTheHighlightedIds_ChangeColour()
    {
        Connector red = Straight(ConnectorKind.Arrow) with { Id = "d", Color = ShapeColor.Red };
        RecordingSurface surface = RenderAll(new ConnectorHighlight(new HashSet<string> { "c", "a", "missing" }, Highlight), Straight(ConnectorKind.Line), red);

        RecordingSurface.PathCall[] paths = ConnectorPaths(surface);
        Assert.Equal(Highlight, paths[0].Stroke!.Value.Color);
        Assert.All(paths.Skip(1), path => Assert.Equal(DiagramTheme.Light.Resolve(ShapeColor.Red).Stroke, path.Stroke!.Value.Color));

        // The shapes are drawn in their own colours.
        Assert.DoesNotContain(surface.Calls.Take(ShapesEnd(surface)).OfType<RecordingSurface.PathCall>(), path => path.Stroke?.Color == Highlight);
    }

    [Fact]
    public void RenderConnector_TakesAColour_ForItsLineAndCaps()
    {
        RecordingSurface surface = new();
        Renderer.RenderConnector(Straight(ConnectorKind.Arrow), ConnectorRouteTests.TwoShapes(200), surface, DiagramTheme.Light, Highlight);

        Assert.All(surface.Calls.OfType<RecordingSurface.PathCall>(), path => Assert.Equal(Highlight, path.Stroke!.Value.Color));
    }
}
