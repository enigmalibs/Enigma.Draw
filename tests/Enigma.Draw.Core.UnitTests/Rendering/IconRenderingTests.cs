using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class IconRenderingTests
{
    private static readonly DiagramRenderer Renderer = new(ApproximateTextMeasurer.Instance);

    private static RecordingSurface Render(IconShape icon)
    {
        RecordingSurface surface = new();
        Renderer.RenderShape(icon, surface, DiagramTheme.Light);

        return surface;
    }

    [Fact]
    public void AKnownIcon_IsDrawnAsSvgPaths_ScaledFromThe256Grid()
    {
        IconShape icon = new() { Id = "i", X = 10, Y = 20, Width = 64, Height = 32, Icon = "star" };

        RecordingSurface surface = Render(icon);

        RecordingSurface.Push push = Assert.IsType<RecordingSurface.Push>(surface.Calls[0]);
        Assert.Equal(Matrix2D.CreateScale(64.0 / 256, 32.0 / 256) * ShapeBounds.LocalToWorld(icon), push.Transform);
        RecordingSurface.SvgCall svg = Assert.Single(surface.Calls.OfType<RecordingSurface.SvgCall>());
        Assert.Equal(DiagramTheme.Light.Text, svg.Fill);
        Assert.Equal(1, svg.Opacity);
        Assert.IsType<RecordingSurface.Pop>(surface.Calls[^1]);
    }

    [Fact]
    public void AColouredIcon_TakesThePaletteEntrysOutline()
    {
        RecordingSurface surface = Render(new IconShape { Id = "i", Icon = "star", Color = ShapeColor.Red });

        Assert.Equal(DiagramTheme.Light.Resolve(ShapeColor.Red).Stroke, surface.Calls.OfType<RecordingSurface.SvgCall>().Single().Fill);
    }

    [Fact]
    public void Duotone_DrawsTwoLayers_OneTranslucent()
    {
        RecordingSurface.SvgCall[] layers = [.. Render(new IconShape { Id = "i", Icon = "star", Weight = IconWeight.Duotone }).Calls.OfType<RecordingSurface.SvgCall>()];

        Assert.Equal(2, layers.Length);
        Assert.Contains(layers, layer => layer.Opacity < 1);
        Assert.Contains(layers, layer => layer.Opacity == 1);
    }

    [Fact]
    public void AnUnknownIcon_DrawsADashedPlaceholder()
    {
        RecordingSurface surface = Render(new IconShape { Id = "i", Width = 64, Height = 64, Icon = "no-such-icon" });

        Assert.Empty(surface.Calls.OfType<RecordingSurface.SvgCall>());
        RecordingSurface.PathCall placeholder = Assert.Single(surface.Calls.OfType<RecordingSurface.PathCall>());
        Assert.Null(placeholder.Fill);
        Assert.Equal(StrokeDash.Dashed, placeholder.Stroke!.Value.Dash);
    }
}
