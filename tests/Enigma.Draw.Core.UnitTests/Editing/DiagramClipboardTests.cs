using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramClipboardTests
{
    private static readonly DiagramDocument Fragment = DiagramDocument.Empty with
    {
        Shapes = [new GeometricShape { Id = "a", X = 10, Y = 20, Text = "Hi" }, new IconShape { Id = "i", Icon = "star" }],
    };

    [Fact]
    public void AFragment_RoundTrips_UnderItsOwnFormat()
    {
        string text = DiagramClipboard.Serialize(Fragment);

        Assert.Contains("\"format\": \"enigma-draw/clipboard\"", text);
        Assert.True(DiagramClipboard.TryParse(text, out DiagramDocument parsed));
        Assert.Equal(Fragment.Shapes, parsed.Shapes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hello world")]
    [InlineData("{ \"format\": ")]
    [InlineData("{ \"format\": \"enigma-draw/clipboard\", \"version\": 2, \"shapes\": [], \"connectors\": [] }")]
    [InlineData("{ \"format\": \"enigma-draw/clipboard\", \"version\": 1, \"shapes\": [], \"connectors\": [] }")]
    public void TextThatIsNotAFragment_IsRefused(string? text)
    {
        Assert.False(DiagramClipboard.TryParse(text, out DiagramDocument fragment));
        Assert.Empty(fragment.Shapes);
    }

    [Fact]
    public void AWholeDiagramFile_IsNotAFragment()
        => Assert.False(DiagramClipboard.TryParse(DiagramSerializer.Serialize(Fragment), out _));

    [Fact]
    public void TextOver32MiB_IsRefused()
        => Assert.False(DiagramClipboard.TryParse(new string(' ', DiagramClipboard.MaxLength + 1), out _));

    [Fact]
    public void AParsedFragment_IsNormalized()
    {
        const string text = """
            { "format": "enigma-draw/clipboard", "version": 1,
              "shapes": [ { "type": "shape", "id": "a", "rotation": -90 }, { "type": "shape", "id": "a" } ], "connectors": [] }
            """;

        Assert.True(DiagramClipboard.TryParse(text, out DiagramDocument fragment));
        Assert.Equal(270, Assert.Single(fragment.Shapes).Rotation);
    }
}
