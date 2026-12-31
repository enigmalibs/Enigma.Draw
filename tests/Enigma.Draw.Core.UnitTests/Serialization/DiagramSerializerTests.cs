using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Serialization;

public sealed class DiagramSerializerTests
{
    [Fact]
    public void ARoundTrip_IsByteStable_ForEveryKindColourAndRouting()
    {
        string json = DiagramSerializer.Serialize(TestDocuments.Everything());

        DiagramDocument read = DiagramSerializer.Deserialize(json);

        Assert.Equal(json, DiagramSerializer.Serialize(read));
        Assert.Equal(Enum.GetValues<ShapeKind>().Length, read.Shapes.Count);
        Assert.Equal(Enum.GetValues<ConnectorKind>().Length, read.Connectors.Count);
        Assert.Contains(read.Connectors, connector => connector.Routing == ConnectorRouting.Straight);
        Assert.Contains(read.Connectors, connector => connector.Target.Point is not null);
    }

    [Fact]
    public void TheEmptyDocument_CarriesFormatAndVersion_InLfOnly_EndingWithANewline()
    {
        string json = DiagramSerializer.Serialize(DiagramDocument.Empty);

        Assert.Contains("\"format\": \"enigma-draw\"", json, StringComparison.Ordinal);
        Assert.Contains("\"version\": 1", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\r", json, StringComparison.Ordinal);
        Assert.EndsWith("}\n", json, StringComparison.Ordinal);
        Assert.False(json.EndsWith("\n\n", StringComparison.Ordinal));
    }

    [Fact]
    public void AGeometricShape_HasTheShapeDiscriminator()
    {
        string json = DiagramSerializer.Serialize(TestDocuments.Everything());

        Assert.Equal(Enum.GetValues<ShapeKind>().Length, Regex.Matches(json, "\"type\": \"shape\"").Count);
    }

    [Fact]
    public void Enums_AreCamelCaseStrings()
    {
        string json = DiagramSerializer.Serialize(TestDocuments.Everything());

        Assert.Contains("\"kind\": \"predefinedProcess\"", json, StringComparison.Ordinal);
        Assert.Contains("\"kind\": \"directedAssociation\"", json, StringComparison.Ordinal);
        Assert.Contains("\"routing\": \"straight\"", json, StringComparison.Ordinal);
        Assert.Contains("\"color\": \"purple\"", json, StringComparison.Ordinal);
        Assert.Contains("\"side\": \"bottom\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnknownProperty_IsIgnored()
    {
        DiagramDocument document = DiagramSerializer.Deserialize(
            """{ "format": "enigma-draw", "version": 1, "future": [1, 2], "shapes": [ { "id": "a", "flavour": "x", "type": "shape", "kind": "ellipse" } ] }""");

        GeometricShape shape = Assert.IsType<GeometricShape>(Assert.Single(document.Shapes));
        Assert.Equal(ShapeKind.Ellipse, shape.Kind);
    }

    [Theory]
    [InlineData("{ not json", DiagramFormatError.Malformed)]
    [InlineData("[]", DiagramFormatError.NotADiagram)]
    [InlineData("{ \"version\": 1 }", DiagramFormatError.NotADiagram)]
    [InlineData("{ \"format\": \"something-else\", \"version\": 1 }", DiagramFormatError.NotADiagram)]
    [InlineData("{ \"format\": \"enigma-draw\", \"version\": 2 }", DiagramFormatError.NewerVersion)]
    [InlineData("{ \"format\": \"enigma-draw\", \"version\": 0 }", DiagramFormatError.Malformed)]
    [InlineData("{ \"format\": \"enigma-draw\" }", DiagramFormatError.Malformed)]
    [InlineData("{ \"format\": \"enigma-draw\", \"version\": 1, \"shapes\": [ { \"id\": \"a\" } ] }", DiagramFormatError.Malformed)]
    [InlineData("{ \"format\": \"enigma-draw\", \"version\": 1, \"shapes\": [ { \"type\": \"blob\", \"id\": \"a\" } ] }", DiagramFormatError.Malformed)]
    [InlineData("{ \"format\": \"enigma-draw\", \"version\": 1, \"shapes\": [ { \"type\": \"shape\", \"id\": \"a\", \"kind\": 3 } ] }", DiagramFormatError.Malformed)]
    [InlineData("{ \"format\": \"enigma-draw\", \"version\": 1, \"shapes\": [ { \"type\": \"shape\", \"id\": \"a\", \"kind\": \"blob\" } ] }", DiagramFormatError.Malformed)]
    public void UnreadableContent_ReportsWhy(string json, DiagramFormatError expected)
    {
        DiagramFormatException exception = Assert.Throws<DiagramFormatException>(() => DiagramSerializer.Deserialize(json));

        Assert.Equal(expected, exception.Error);
    }

    // A list, a number in quotes or a padded name is not a name: combined, "bottom, left" was side 7, which
    // nothing can draw.
    [Theory]
    [InlineData("\"shapes\": [ { \"type\": \"shape\", \"id\": \"a\", \"color\": \"gray, blue\" } ]")]
    [InlineData("\"shapes\": [ { \"type\": \"shape\", \"id\": \"a\", \"kind\": \"3\" } ]")]
    [InlineData("\"shapes\": [ { \"type\": \"shape\", \"id\": \"a\", \"kind\": \" ellipse\" } ]")]
    [InlineData("\"shapes\": [ { \"type\": \"shape\", \"id\": \"a\", \"kind\": null } ]")]
    [InlineData("\"connectors\": [ { \"id\": \"c\", \"source\": { \"shape\": \"a\", \"side\": \"bottom, left\" } } ]")]
    public void AnEnumerationValueThatIsNotOneName_IsMalformed(string content)
    {
        string json = $$"""{ "format": "enigma-draw", "version": 1, {{content}} }""";

        Assert.Equal(DiagramFormatError.Malformed, Assert.Throws<DiagramFormatException>(() => DiagramSerializer.Deserialize(json)).Error);
    }

    [Fact]
    public void AnEnumerationName_IsReadInAnyLetterCase()
    {
        DiagramDocument document = DiagramSerializer.Deserialize(
            """{ "format": "enigma-draw", "version": 1, "shapes": [ { "type": "shape", "id": "a", "kind": "PredefinedProcess", "color": "GRAY" } ] }""");

        GeometricShape shape = Assert.IsType<GeometricShape>(Assert.Single(document.Shapes));
        Assert.Equal((ShapeKind.PredefinedProcess, ShapeColor.Gray), (shape.Kind, shape.Color));
    }

    [Theory]
    [InlineData(typeof(AnchorSide))]
    [InlineData(typeof(ConnectorKind))]
    [InlineData(typeof(ConnectorRouting))]
    [InlineData(typeof(IconWeight))]
    [InlineData(typeof(ShapeColor))]
    [InlineData(typeof(ShapeKind))]
    [InlineData(typeof(UmlClassifierKind))]
    public void EveryEnumerationValue_RoundTripsAsItsCamelCaseName(Type type)
    {
        foreach (object value in Enum.GetValues(type))
        {
            string name = value.ToString()!;
            string json = JsonSerializer.Serialize(value, type, DiagramSerializer.Options);

            Assert.Equal($"\"{char.ToLowerInvariant(name[0])}{name[1..]}\"", json);
            Assert.Equal(value, JsonSerializer.Deserialize(json, type, DiagramSerializer.Options));
        }
    }

    [Fact]
    public void NestingBeyondTheLimit_IsMalformed()
    {
        string deep = "{ \"format\": \"enigma-draw\", \"version\": 1, \"x\": " + string.Concat(Enumerable.Repeat("[", 40)) + string.Concat(Enumerable.Repeat("]", 40)) + " }";

        Assert.Equal(DiagramFormatError.Malformed, Assert.Throws<DiagramFormatException>(() => DiagramSerializer.Deserialize(deep)).Error);
    }

    [Fact]
    public void TheFileFormatExample_LoadsVerbatimAndRoundTrips()
    {
        string markdown = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", "file-format.md"));
        Match block = Regex.Match(markdown, "```json\n(?<json>.*?)```", RegexOptions.Singleline);
        Assert.True(block.Success, "docs/file-format.md has a ```json example.");
        string json = block.Groups["json"].Value;

        DiagramDocument document = DiagramSerializer.Deserialize(json);

        Assert.Equal(json, DiagramSerializer.Serialize(document));
        Assert.Equal(3, document.Shapes.Count);
        Assert.Equal(3, document.Connectors.Count);
    }

    [Fact]
    public void AShapesFont_RoundTrips_AndTheDefaultFamilyIsLeftOut()
    {
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a", FontSize = 24, FontFamily = "DejaVu Serif" }, new GeometricShape { Id = "b" }],
        };

        string json = DiagramSerializer.Serialize(document);
        DiagramDocument read = DiagramSerializer.Deserialize(json);

        Assert.Contains("\"fontSize\": 24,", json, StringComparison.Ordinal);
        Assert.Contains("\"fontFamily\": \"DejaVu Serif\"", json, StringComparison.Ordinal);
        Assert.Single(Regex.Matches(json, "fontFamily"));
        GeometricShape a = Assert.IsType<GeometricShape>(read.Shapes[0]);
        Assert.Equal(24, a.FontSize);
        Assert.Equal("DejaVu Serif", a.FontFamily);
        GeometricShape b = Assert.IsType<GeometricShape>(read.Shapes[1]);
        Assert.Equal(GeometricShape.DefaultFontSize, b.FontSize);
        Assert.Null(b.FontFamily);
    }

    [Fact]
    public void AShapeWithoutFontProperties_TakesTheDefaults()
    {
        const string Json = """
            { "format": "enigma-draw", "version": 1, "shapes": [ { "type": "shape", "id": "a", "text": "Hi" } ] }
            """;

        GeometricShape shape = Assert.IsType<GeometricShape>(Assert.Single(DiagramSerializer.Deserialize(Json).Shapes));

        Assert.Equal(13, shape.FontSize);
        Assert.Null(shape.FontFamily);
    }

    [Fact]
    public void AnEndsPosition_RoundTrips_AndIsLeftOutWhenUnset()
    {
        DiagramDocument document = DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b", X = 300 }],
            Connectors = [new Connector { Id = "c", Source = ConnectorEnd.Attached("a", AnchorSide.Top, 0.25), Target = ConnectorEnd.Attached("b", AnchorSide.Left) }],
        };

        string json = DiagramSerializer.Serialize(document);
        Connector read = Assert.Single(DiagramSerializer.Deserialize(json).Connectors);

        Assert.Single(Regex.Matches(json, "\"position\": 0.25"));
        Assert.Single(Regex.Matches(json, "position"));
        Assert.Equal(0.25, read.Source.Position);
        Assert.Null(read.Target.Position);
        Assert.Equal(json, DiagramSerializer.Serialize(DiagramSerializer.Deserialize(json)));
    }
}
