using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Export;

public sealed class SvgExporterTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly ITextMeasurer Measurer = ApproximateTextMeasurer.Instance;

    private static XElement Export(DiagramDocument document, bool background = true, DiagramTheme? theme = null)
    {
        string? svg = SvgExporter.Export(document, theme ?? DiagramTheme.Light, Measurer, background);

        Assert.NotNull(svg);
        Assert.DoesNotContain("\r", svg, StringComparison.Ordinal);
        Assert.EndsWith("</svg>\n", svg, StringComparison.Ordinal);

        return XDocument.Parse(svg).Root!;
    }

    private static DiagramDocument Of(params Shape[] shapes) => DiagramDocument.Empty with { Shapes = [.. shapes] };

    [Fact]
    public void AnEmptyDocument_ExportsNothing()
        => Assert.Null(SvgExporter.Export(DiagramDocument.Empty, DiagramTheme.Light, Measurer, includeBackground: true));

    [Fact]
    public void TheViewBox_IsTheContentBounds()
    {
        XElement root = Export(Of(new GeometricShape { Id = "a", X = 10, Y = 20, Width = 100, Height = 50 }));

        Assert.Equal(Svg + "svg", root.Name);
        Assert.Equal("-6 4 132 82", root.Attribute("viewBox")!.Value);
        Assert.Equal(("132", "82"), (root.Attribute("width")!.Value, root.Attribute("height")!.Value));
    }

    [Fact]
    public void TheBackground_IsOptional()
    {
        DiagramDocument document = Of(new GeometricShape { Id = "a" });

        XElement withBackground = Export(document, background: true, theme: DiagramTheme.Dark);
        Assert.Equal(DiagramTheme.Dark.CanvasBackground.ToRgbHex(), withBackground.Element(Svg + "rect")!.Attribute("fill")!.Value);

        Assert.Null(Export(document, background: false).Element(Svg + "rect"));
    }

    [Fact]
    public void EachPlainShape_IsOnePath()
    {
        XElement root = Export(Of(
            new GeometricShape { Id = "a", Kind = ShapeKind.Ellipse },
            new GeometricShape { Id = "b", X = 200, Kind = ShapeKind.Diamond, Color = ShapeColor.Red }));

        Assert.Equal(2, root.Descendants(Svg + "path").Count());
        Assert.Equal(DiagramTheme.Light.Resolve(ShapeColor.Red).Fill.ToRgbHex(), root.Descendants(Svg + "path").Last().Attribute("fill")!.Value);
    }

    [Fact]
    public void ARotatedShape_SitsInARotatingGroup()
    {
        XElement root = Export(Of(new GeometricShape { Id = "a", Rotation = 30 }));

        string matrix = root.Descendants(Svg + "g").Single().Attribute("transform")!.Value;
        Assert.StartsWith(string.Create(CultureInfo.InvariantCulture, $"matrix({Math.Round(Math.Cos(Math.PI / 6), 2)} 0.5 -0.5 "), matrix, StringComparison.Ordinal);
    }

    [Fact]
    public void ShapeText_IsRealText()
    {
        XElement root = Export(Of(new GeometricShape { Id = "a", Width = 200, Text = "Hello & bye" }));

        XElement text = root.Descendants(Svg + "text").Single();
        Assert.Equal("Hello & bye", text.Value);
        Assert.Equal(SvgDrawingSurface.FontFamily, text.Attribute("font-family")!.Value);
    }

    [Fact]
    public void AnIcon_IsAFilledPath()
    {
        XElement root = Export(Of(new IconShape { Id = "i", Icon = "Gear", Width = 64, Height = 64 }));

        XElement path = root.Descendants(Svg + "path").Single();
        Assert.Null(path.Attribute("stroke"));
        Assert.NotEqual("none", path.Attribute("fill")!.Value);
    }

    [Fact]
    public void AClassifier_KeepsItsNotation()
    {
        UmlClassifierShape shape = UmlClassifierLayout.Normalize(
            new UmlClassifierShape
            {
                Id = "c",
                Name = "Shape",
                IsAbstract = true,
                Attributes = [UmlMemberText.Parse("+ {static} count: int")],
                Operations = [UmlMemberText.Parse("+ Area(): double")],
            },
            Measurer);

        XElement[] texts = [.. Export(Of(shape)).Descendants(Svg + "text")];

        Assert.Equal(["Shape", "+ count: int", "+ Area(): double"], texts.Select(text => text.Value));
        Assert.Equal(("italic", "700"), (texts[0].Attribute("font-style")?.Value, texts[0].Attribute("font-weight")?.Value));
        Assert.Equal("underline", texts[1].Attribute("text-decoration")?.Value);
    }

    [Fact]
    public void ConnectorLabels_AreInsideTheExport()
    {
        // Two shapes one above the other, 120 wide: the label, centred on the vertical route, is wider.
        DiagramDocument document = Of(new GeometricShape { Id = "a", Width = 120, Height = 60 }, new GeometricShape { Id = "b", Y = 300, Width = 120, Height = 60 }) with
        {
            Connectors = [new Connector { Id = "k", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b"), Label = "a very long label indeed, wider than the shapes" }],
        };

        XElement root = Export(document);

        Assert.Contains(root.Descendants(Svg + "text"), text => text.Value.StartsWith("a very long", StringComparison.Ordinal));
        Assert.True(DiagramExport.ContentBounds(document, Measurer)!.Value.X < -100);
    }

    [Theory]
    [InlineData("shapes.edraw")]
    [InlineData("connectors.edraw")]
    [InlineData("uml-class.edraw")]
    public void TheSamples_ExportAsWellFormedSvg(string sample)
    {
        DiagramDocument document = DiagramSerializer.Deserialize(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "samples", sample)));

        XElement root = Export(UmlNormalizer.Normalize(document, Measurer));

        Assert.NotEmpty(root.Descendants(Svg + "path"));
        Rect2D bounds = DiagramExport.ContentBounds(document, Measurer)!.Value;
        Assert.Equal(
            string.Join(' ', new[] { bounds.X, bounds.Y, bounds.Width, bounds.Height }.Select(PathData.FormatNumber)),
            root.Attribute("viewBox")!.Value);
    }

    [Fact]
    public void AControlCharacterInAnyText_LeavesTheFileWellFormed()
    {
        const string Text = "a\u000Bb";
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "a", Text = Text, FontFamily = Text },
                new UmlClassifierShape { Id = "b", X = 300, Name = Text, Attributes = [new UmlMember { Signature = Text }] },
            ],
            Connectors =
            [
                new Connector { Id = "c", Source = new ConnectorEnd { ShapeId = "a" }, Target = new ConnectorEnd { ShapeId = "b" }, Label = Text },
            ],
        };

        XElement root = Export(document);

        Assert.Equal(4, root.Descendants(Svg + "text").Count(text => text.Value == "ab"));
    }
}
