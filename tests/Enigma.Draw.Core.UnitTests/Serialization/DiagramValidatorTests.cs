using System;
using System.Collections.Immutable;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Serialization;

public sealed class DiagramValidatorTests
{
    private static GeometricShape Box(string id) => new() { Id = id, X = 0, Y = 0, Width = 100, Height = 50 };

    private static DiagramDocument With(params Shape[] shapes) => DiagramDocument.Empty with { Shapes = [.. shapes] };

    [Fact]
    public void AValidDocument_ComesBackReferenceEqual()
    {
        DiagramDocument document = TestDocuments.Everything();

        Assert.Same(document, DiagramValidator.Normalize(document));
    }

    [Fact]
    public void ShapesWithAMissingOrDuplicateId_AreDropped()
    {
        DiagramDocument normalized = DiagramValidator.Normalize(With(Box("a"), Box(""), Box(null!), Box("a"), Box("b")));

        Assert.Equal(["a", "b"], normalized.Shapes.ConvertAll(shape => shape.Id));
    }

    [Fact]
    public void IdsAreUniqueAcrossShapesAndConnectors()
    {
        DiagramDocument document = With(Box("a"), Box("b")) with
        {
            Connectors = [new Connector { Id = "a", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") }],
        };

        Assert.Empty(DiagramValidator.Normalize(document).Connectors);
    }

    [Theory]
    [InlineData(double.NaN, 0, 100, 50, 0)]
    [InlineData(0, double.PositiveInfinity, 100, 50, 0)]
    [InlineData(0, 0, double.NaN, 50, 0)]
    [InlineData(0, 0, 100, double.NegativeInfinity, 0)]
    [InlineData(0, 0, 100, 50, double.NaN)]
    public void ShapesWithANonFiniteValue_AreDropped(double x, double y, double width, double height, double rotation)
    {
        Shape bad = Box("bad") with { X = x, Y = y, Width = width, Height = height, Rotation = rotation };

        Assert.Equal(["ok"], DiagramValidator.Normalize(With(bad, Box("ok"))).Shapes.ConvertAll(shape => shape.Id));
    }

    [Fact]
    public void SizesAndPositions_AreClamped()
    {
        Shape shape = Box("a") with { X = -5_000_000, Y = 2_000_000, Width = 2, Height = 500_000 };

        Shape normalized = Assert.Single(DiagramValidator.Normalize(With(shape)).Shapes);

        Assert.Equal(new Rect2D(-1_000_000, 1_000_000, 10, 100_000), normalized.Bounds);
    }

    [Fact]
    public void Rotation_IsNormalized()
        => Assert.Equal(270, Assert.Single(DiagramValidator.Normalize(With(Box("a") with { Rotation = -90 })).Shapes).Rotation);

    [Fact]
    public void CornerRadius_IsClampedToHalfTheShorterSide()
    {
        GeometricShape normalized = Assert.IsType<GeometricShape>(Assert.Single(
            DiagramValidator.Normalize(With(Box("a") with { CornerRadius = 80 }, Box("b") with { CornerRadius = -3 })).Shapes.GetRange(0, 1)));

        Assert.Equal(25, normalized.CornerRadius);
        Assert.Equal(0, ((GeometricShape)DiagramValidator.Normalize(With(Box("b") with { CornerRadius = -3 })).Shapes[0]).CornerRadius);
    }

    [Fact]
    public void ANullText_BecomesEmpty()
        => Assert.Equal(string.Empty, ((GeometricShape)DiagramValidator.Normalize(With(Box("a") with { Text = null! })).Shapes[0]).Text);

    [Fact]
    public void Connectors_AreDroppedForAMissingIdOrEndOrAnUnresolvableEndOrASelfJoin()
    {
        DiagramDocument document = With(Box("a"), Box("b")) with
        {
            Connectors =
            [
                new Connector { Id = null!, Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
                new Connector { Id = "nullEnd", Source = null!, Target = ConnectorEnd.Attached("b") },
                new Connector { Id = "nowhere", Source = ConnectorEnd.Attached("a"), Target = new ConnectorEnd { ShapeId = "zz" } },
                new Connector { Id = "nanPoint", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Free(new Point2D(double.NaN, 0)) },
                new Connector { Id = "self", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("a", AnchorSide.Top) },
                new Connector { Id = "ok", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
                new Connector { Id = "ok", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
            ],
        };

        Assert.Equal(["ok"], DiagramValidator.Normalize(document).Connectors.ConvertAll(connector => connector.Id));
    }

    [Fact]
    public void AnEndOnAnUnknownShapeWithAPoint_BecomesFree()
    {
        DiagramDocument document = With(Box("a")) with
        {
            Connectors = [new Connector { Id = "c", Source = ConnectorEnd.Attached("a"), Target = new ConnectorEnd { ShapeId = "gone", Point = new Point2D(5, 6) } }],
        };

        ConnectorEnd target = Assert.Single(DiagramValidator.Normalize(document).Connectors).Target;

        Assert.Null(target.ShapeId);
        Assert.Equal(new Point2D(5, 6), target.Point);
    }

    [Fact]
    public void NullLabels_BecomeEmpty()
    {
        DiagramDocument document = With(Box("a"), Box("b")) with
        {
            Connectors = [new Connector { Id = "c", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b"), Label = null!, SourceLabel = null!, TargetLabel = null! }],
        };

        Connector connector = Assert.Single(DiagramValidator.Normalize(document).Connectors);

        Assert.Equal((string.Empty, string.Empty, string.Empty), (connector.Label, connector.SourceLabel, connector.TargetLabel));
    }

    [Fact]
    public void NullListsAndElements_AreTolerated()
    {
        DiagramDocument document = DiagramDocument.Empty with { Shapes = null!, Connectors = [null!] };

        DiagramDocument normalized = DiagramValidator.Normalize(document);

        Assert.Empty(normalized.Shapes);
        Assert.Empty(normalized.Connectors);
    }

    [Theory]
    [InlineData(2, 4)]
    [InlineData(13, 13)]
    [InlineData(24.5, 24.5)]
    [InlineData(1000, 400)]
    [InlineData(double.NaN, 13)]
    [InlineData(double.PositiveInfinity, 13)]
    public void AFontSize_IsClampedToItsRange(double size, double expected)
    {
        DiagramDocument normalized = DiagramValidator.Normalize(With(Box("a") with { FontSize = size }));

        Assert.Equal(expected, ((GeometricShape)normalized.Shapes[0]).FontSize);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  DejaVu Serif ", "DejaVu Serif")]
    public void AFontFamily_IsTrimmed_AndABlankOneIsTheDefault(string? family, string? expected)
    {
        DiagramDocument normalized = DiagramValidator.Normalize(With(Box("a") with { FontFamily = family }));

        Assert.Equal(expected, ((GeometricShape)normalized.Shapes[0]).FontFamily);
    }

    [Theory]
    [InlineData(AnchorSide.Top, 0.25, 0.25)]
    [InlineData(AnchorSide.Top, -1, 0d)]
    [InlineData(AnchorSide.Left, 4, 1d)]
    [InlineData(AnchorSide.Bottom, double.NaN, null)]
    [InlineData(AnchorSide.Right, double.PositiveInfinity, null)]
    [InlineData(AnchorSide.Auto, 0.5, null)]
    public void AnEndsPosition_IsClamped_AndDroppedWhereItCannotHold(AnchorSide side, double position, double? expected)
    {
        DiagramDocument document = With(Box("a"), Box("b")) with
        {
            Connectors = [new Connector { Id = "c", Source = ConnectorEnd.Attached("a", side, position), Target = ConnectorEnd.Attached("b") }],
        };

        Connector connector = Assert.Single(DiagramValidator.Normalize(document).Connectors);

        Assert.Equal(expected, connector.Source.Position);
        Assert.Equal(side, connector.Source.Side);
    }

    [Fact]
    public void AFreeEnd_LosesItsPosition_AndAValidOneIsKeptAsIs()
    {
        ConnectorEnd positioned = ConnectorEnd.Attached("a", AnchorSide.Top, 0.4);
        DiagramDocument document = With(Box("a")) with
        {
            Connectors = [new Connector { Id = "c", Source = positioned, Target = new ConnectorEnd { Point = new Point2D(500, 500), Position = 0.3 } }],
        };

        Connector connector = Assert.Single(DiagramValidator.Normalize(document).Connectors);

        Assert.Same(positioned, connector.Source);
        Assert.Null(connector.Target.Position);
    }

    [Fact]
    public void AFreeEndFarAway_IsClampedLikeAShape_AndTheDiagramStillFitsAndExports()
    {
        DiagramDocument document = DiagramDocument.Empty with
        {
            Connectors = [new Connector { Id = "c", Source = ConnectorEnd.Free(new Point2D(-1e308, 20)), Target = ConnectorEnd.Free(new Point2D(1e308, 1e308)) }],
        };

        DiagramDocument normalized = DiagramValidator.Normalize(document);

        Connector connector = Assert.Single(normalized.Connectors);
        Assert.Equal(new Point2D(-1_000_000, 20), connector.Source.Point);
        Assert.Equal(new Point2D(1_000_000, 1_000_000), connector.Target.Point);

        Rect2D bounds = DiagramExport.ContentBounds(normalized, ApproximateTextMeasurer.Instance)!.Value;
        Assert.True(double.IsFinite(bounds.X) && double.IsFinite(bounds.Width) && double.IsFinite(bounds.Height));

        string svg = SvgExporter.Export(normalized, DiagramTheme.Light, ApproximateTextMeasurer.Instance, includeBackground: true)!;
        Assert.DoesNotContain("NaN", svg, StringComparison.Ordinal);
        Assert.DoesNotContain("Infinity", svg, StringComparison.Ordinal);
    }

    [Fact]
    public void LineEnds_AreLineFeeds_InEveryText()
    {
        const string written = "one\r\ntwo\rthree\nfour";
        const string expected = "one\ntwo\nthree\nfour";
        ImmutableList<UmlMember> members = [new UmlMember { Signature = written }];

        DiagramDocument document = DiagramValidator.Normalize(DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "a", Text = written },
                new UmlClassifierShape { Id = "b", Name = written, Attributes = members, Operations = members, Literals = [written] },
            ],
            Connectors =
            [
                new Connector { Id = "ab", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b"), Label = written, SourceLabel = written, TargetLabel = written },
            ],
        });

        Assert.Equal(expected, Assert.IsType<GeometricShape>(document.Shapes[0]).Text);
        UmlClassifierShape classifier = Assert.IsType<UmlClassifierShape>(document.Shapes[1]);
        Assert.Equal([expected, expected, expected, expected], [classifier.Name, classifier.Attributes[0].Signature, classifier.Operations[0].Signature, classifier.Literals[0]]);
        Connector connector = document.Connectors[0];
        Assert.Equal([expected, expected, expected], [connector.Label, connector.SourceLabel, connector.TargetLabel]);
        Assert.Same(document, DiagramValidator.Normalize(document));
    }
}
