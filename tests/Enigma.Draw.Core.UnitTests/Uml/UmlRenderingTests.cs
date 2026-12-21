using System.Linq;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.UnitTests.Rendering;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

public sealed class UmlRenderingTests
{
    private static readonly DiagramRenderer Renderer = new(ApproximateTextMeasurer.Instance);

    private static RecordingSurface Render(UmlClassifierShape shape)
    {
        RecordingSurface surface = new();
        Renderer.RenderShape(UmlClassifierLayout.Normalize(shape, ApproximateTextMeasurer.Instance), surface, DiagramTheme.Light);

        return surface;
    }

    [Fact]
    public void AClass_HasTwoSeparators_AnEnumerationOne()
    {
        Assert.Equal(2, Render(UmlClassifierLayoutTests.Class(1, 0)).Calls.OfType<RecordingSurface.PathCall>().Count(path => path.Fill is null));
        Assert.Single(
            Render(new UmlClassifierShape { Id = "e", Kind = UmlClassifierKind.Enumeration, Literals = ["A"] }).Calls.OfType<RecordingSurface.PathCall>(),
            path => path.Fill is null);
    }

    [Fact]
    public void TheBox_TakesThePaletteEntry()
    {
        RecordingSurface.PathCall box = Render(UmlClassifierLayoutTests.Class(0, 0) with { Color = ShapeColor.Teal }).Calls.OfType<RecordingSurface.PathCall>().First();

        Assert.Equal(DiagramTheme.Light.Resolve(ShapeColor.Teal).Fill, box.Fill);
        Assert.Equal(DiagramTheme.Light.Resolve(ShapeColor.Teal).Stroke, box.Stroke!.Value.Color);
    }

    [Fact]
    public void TheNotation_IsDrawn()
    {
        UmlClassifierShape shape = UmlClassifierLayoutTests.Class(0, 0) with
        {
            Name = "Shape",
            IsAbstract = true,
            Attributes = [new UmlMember { Visibility = UmlVisibility.Public, Signature = "count: int", IsStatic = true }],
            Operations = [new UmlMember { Visibility = UmlVisibility.Public, Signature = "Area(): double", IsAbstract = true }],
        };

        RecordingSurface.TextCall[] texts = [.. Render(shape).Calls.OfType<RecordingSurface.TextCall>()];

        Assert.Equal(["Shape", "+ count: int", "+ Area(): double"], texts.Select(text => text.Line.Text));
        Assert.True(texts[0].Style.Italic && texts[0].Style.Bold);
        Assert.True(texts[1].Style.Underline);
        Assert.True(texts[2].Style.Italic);
        Assert.All(texts, text => Assert.Equal(DiagramTheme.Light.Text, text.Color));
        Assert.Equal(UmlClassifierLayout.PaddingX, texts[1].Line.Origin.X);
    }

    [Fact]
    public void AnInterface_ShowsItsKeyword()
        => Assert.Contains(
            Render(UmlClassifierLayoutTests.Class(0, 0) with { Kind = UmlClassifierKind.Interface }).Calls.OfType<RecordingSurface.TextCall>(),
            text => text.Line.Text == "«interface»" && text.Style.FontSize == 11);
}
