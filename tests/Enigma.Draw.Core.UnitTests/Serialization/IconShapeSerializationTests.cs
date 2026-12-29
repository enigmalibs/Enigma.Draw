using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Serialization;

public sealed class IconShapeSerializationTests
{
    private static DiagramDocument With(IconShape icon) => DiagramDocument.Empty with { Shapes = [icon] };

    [Fact]
    public void AnIconShape_RoundTrips_WithItsDiscriminator()
    {
        IconShape icon = new() { Id = "i", X = 10, Y = 20, Width = 64, Height = 64, Icon = "arrow-right", Weight = IconWeight.Duotone, Color = ShapeColor.Teal };

        string json = DiagramSerializer.Serialize(With(icon));

        Assert.Contains("\"type\": \"icon\"", json);
        Assert.Contains("\"icon\": \"arrow-right\"", json);
        Assert.Contains("\"weight\": \"duotone\"", json);
        Assert.Equal(icon, Assert.Single(DiagramSerializer.Deserialize(json).Shapes));
    }

    [Fact]
    public void TheDefaults_AreAStarInRegular()
    {
        IconShape icon = new() { Id = "i" };

        Assert.Equal("star", icon.Icon);
        Assert.Equal(IconWeight.Regular, icon.Weight);
    }

    [Theory]
    [InlineData("", "question")]
    [InlineData("   ", "question")]
    [InlineData("ArrowRight", "arrow-right")]
    [InlineData("arrowRight", "arrow-right")]
    [InlineData("arrow-right", "arrow-right")]
    [InlineData("no-such-icon", "no-such-icon")]
    public void TheValidator_NormalizesTheName(string name, string expected)
    {
        DiagramDocument normalized = DiagramValidator.Normalize(With(new IconShape { Id = "i", Icon = name }));

        Assert.Equal(expected, ((IconShape)normalized.Shapes[0]).Icon);
    }

    [Fact]
    public void TheValidator_TurnsANullNameIntoQuestion()
    {
        DiagramDocument normalized = DiagramValidator.Normalize(With(new IconShape { Id = "i", Icon = null! }));

        Assert.Equal("question", ((IconShape)normalized.Shapes[0]).Icon);
    }

    [Fact]
    public void AFileNamingAnUnknownIcon_Opens()
    {
        const string json = """
            { "format": "enigma-draw", "version": 1,
              "shapes": [ { "type": "icon", "id": "i", "icon": "no-such-icon" } ], "connectors": [] }
            """;

        Assert.Equal("no-such-icon", ((IconShape)Assert.Single(DiagramSerializer.Deserialize(json).Shapes)).Icon);
    }
}
