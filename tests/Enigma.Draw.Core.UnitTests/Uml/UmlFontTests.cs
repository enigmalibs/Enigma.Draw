using System;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.UnitTests.Rendering;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

/// <summary>
/// A classifier's font size and family: the layout scales with the size, every text takes the family.
/// </summary>
public sealed class UmlFontTests
{
    private static readonly ITextMeasurer Measurer = ApproximateTextMeasurer.Instance;

    private static UmlClassifierShape Interface(double fontSize, string? family = null)
        => UmlClassifierLayoutTests.Class(1, 1) with { Kind = UmlClassifierKind.Interface, FontSize = fontSize, FontFamily = family };

    [Fact]
    public void AtTwiceTheDefaultSize_TheLayoutDoubles()
    {
        UmlLayout normal = UmlClassifierLayout.Compute(Interface(12), Measurer);
        UmlLayout big = UmlClassifierLayout.Compute(Interface(24, "DejaVu Serif"), Measurer);

        Assert.Equal(2 * normal.MinSize.Height, big.MinSize.Height);
        Assert.Equal(normal.Rows.Select(row => 2 * row.Bounds.Y), big.Rows.Select(row => row.Bounds.Y));
        Assert.Equal(normal.Rows.Select(row => 2 * row.Bounds.Height), big.Rows.Select(row => row.Bounds.Height));
        Assert.Equal(normal.Compartments.Select(compartment => 2 * compartment.Bounds.Height), big.Compartments.Select(compartment => compartment.Bounds.Height));
        Assert.Equal((2d, 16d, 40d, 8d), (big.Scale, big.PaddingX, big.LineHeight, big.CompartmentPaddingY));
    }

    [Fact]
    public void EveryRow_TakesTheScaledSizeAndTheFamily()
    {
        UmlLayout layout = UmlClassifierLayout.Compute(Interface(24, "DejaVu Serif"), Measurer);

        Assert.Equal(new TextStyle(22, FontFamily: "DejaVu Serif"), layout.Rows[0].Style);
        Assert.Equal(new TextStyle(26, Bold: true, FontFamily: "DejaVu Serif"), layout.Rows[1].Style);
        Assert.Equal(new TextStyle(24, FontFamily: "DejaVu Serif"), layout.Rows[2].Style);
        Assert.Equal(new TextStyle(24, FontFamily: "DejaVu Serif"), layout.Rows[3].Style);
    }

    [Fact]
    public void AnEnumerationsLiterals_TakeTheMemberSize()
    {
        UmlClassifierShape shape = new() { Id = "e", Kind = UmlClassifierKind.Enumeration, Literals = ["Red"], FontSize = 18 };

        Assert.Equal(new TextStyle(18), UmlClassifierLayout.Compute(shape, Measurer).Rows.Last().Style);
    }

    [Fact]
    public void TheMinimumWidth_ScalesWithTheFont()
        => Assert.Equal(200, UmlClassifierLayout.Compute(UmlClassifierLayoutTests.Class(0, 0) with { FontSize = 24 }, Measurer).MinSize.Width);

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void AnUnusableSize_LaysOutAtTheDefault(double size)
        => Assert.Equal(1, UmlClassifierLayout.ScaleOf(UmlClassifierLayoutTests.Class(0, 0) with { FontSize = size }));

    [Fact]
    public void Normalize_GrowsTheBoxWithTheFont()
    {
        UmlClassifierShape normal = UmlClassifierLayout.Normalize(Interface(12), Measurer);
        UmlClassifierShape big = UmlClassifierLayout.Normalize(normal with { FontSize = 24 }, Measurer);

        Assert.Equal(2 * normal.Height, big.Height);
        Assert.True(big.Width >= 200);
    }

    [Fact]
    public void TheFont_RoundTrips()
    {
        UmlClassifierShape shape = new() { Id = "c", FontSize = 24, FontFamily = "DejaVu Serif" };

        string json = DiagramSerializer.Serialize(DiagramDocument.Empty with { Shapes = [shape] });
        UmlClassifierShape back = Assert.IsType<UmlClassifierShape>(Assert.Single(DiagramSerializer.Deserialize(json).Shapes));

        Assert.Contains("\"fontSize\": 24", json, StringComparison.Ordinal);
        Assert.Contains("\"fontFamily\": \"DejaVu Serif\"", json, StringComparison.Ordinal);
        Assert.Equal((24d, "DejaVu Serif"), (back.FontSize, back.FontFamily));
    }

    [Fact]
    public void AFileWithoutAFont_LoadsTheDefault()
    {
        const string json = """
            { "format": "enigma-draw", "version": 1, "shapes": [ { "type": "umlClassifier", "id": "c" } ], "connectors": [] }
            """;

        UmlClassifierShape shape = Assert.IsType<UmlClassifierShape>(Assert.Single(DiagramSerializer.Deserialize(json).Shapes));

        Assert.Equal((UmlClassifierShape.DefaultFontSize, (string?)null), (shape.FontSize, shape.FontFamily));
    }

    [Theory]
    [InlineData(1000, 400)]
    [InlineData(1, 4)]
    [InlineData(double.NaN, 12)]
    [InlineData(17.5, 17.5)]
    public void TheValidator_ClampsTheSize(double size, double expected)
    {
        DiagramDocument document = DiagramValidator.Normalize(DiagramDocument.Empty with { Shapes = [new UmlClassifierShape { Id = "c", FontSize = size }] });

        Assert.Equal(expected, ((UmlClassifierShape)document.Shapes[0]).FontSize);
    }

    [Theory]
    [InlineData("  Serif ", "Serif")]
    [InlineData("   ", null)]
    [InlineData("", null)]
    public void TheValidator_TrimsTheFamily(string family, string? expected)
    {
        DiagramDocument document = DiagramValidator.Normalize(DiagramDocument.Empty with { Shapes = [new UmlClassifierShape { Id = "c", FontFamily = family }] });

        Assert.Equal(expected, ((UmlClassifierShape)document.Shapes[0]).FontFamily);
    }

    [Fact]
    public void TheInlineEditor_TakesTheClassifiersFont()
    {
        DiagramDocument document = DiagramDocument.Empty with { Shapes = [Interface(24, "DejaVu Serif") with { IsAbstract = false }] };

        Assert.Equal(new TextStyle(26, Bold: true, FontFamily: "DejaVu Serif"), TextEditing.FontOf(document, new TextEditTarget("c", TextEditPart.UmlName)));
        Assert.Equal(new TextStyle(24, FontFamily: "DejaVu Serif"), TextEditing.FontOf(document, new TextEditTarget("c", TextEditPart.UmlAttribute, 0)));
        Assert.Equal(new TextStyle(24, FontFamily: "DejaVu Serif"), TextEditing.FontOf(document, new TextEditTarget("c", TextEditPart.UmlOperation, -1, IsNew: true)));
    }

    [Fact]
    public void ANewRow_IsPlacedWithTheScaledLineHeight()
    {
        DiagramSession session = new(new DiagramEditor(DiagramDocument.Empty with { Shapes = [Interface(24) with { X = 0, Y = 0 }] }), Measurer);
        UmlLayout layout = UmlClassifierLayout.Compute((UmlClassifierShape)session.Editor.Document.Shapes[0], Measurer);
        UmlCompartment attributes = layout.Compartments.First(compartment => compartment.Part == UmlPart.Attribute);

        Rect2D bounds = TextEditing.GetWorldBounds(session, new TextEditTarget("c", TextEditPart.UmlAttribute, -1, IsNew: true));

        Assert.Equal(40, bounds.Height);
        Assert.Equal(attributes.Bounds.Y + 8 + 40, bounds.Y);
    }

    [Fact]
    public void TheRenderer_SetsEveryTextInTheFamily_FromTheScaledInset()
    {
        RecordingSurface surface = new();
        new DiagramRenderer(Measurer).RenderShape(UmlClassifierLayout.Normalize(Interface(24, "DejaVu Serif"), Measurer), surface, DiagramTheme.Light);

        RecordingSurface.TextCall[] texts = [.. surface.Calls.OfType<RecordingSurface.TextCall>()];

        Assert.Equal(4, texts.Length);
        Assert.All(texts, text => Assert.Equal("DejaVu Serif", text.Style.FontFamily));
        Assert.Equal(16, texts[2].Line.Origin.X);
    }
}
