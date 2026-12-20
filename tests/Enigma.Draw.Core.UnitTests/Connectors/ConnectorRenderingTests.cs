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
}
