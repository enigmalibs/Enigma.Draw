using System;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.UnitTests.Serialization;

/// <summary>
/// Documents shared by the serialization tests.
/// </summary>
internal static class TestDocuments
{
    /// <summary>
    /// One shape of every kind in every colour, one connector of every kind, both routings, a free end
    /// and every label.
    /// </summary>
    public static DiagramDocument Everything()
    {
        ShapeKind[] kinds = Enum.GetValues<ShapeKind>();
        ShapeColor[] colors = Enum.GetValues<ShapeColor>();
        ConnectorKind[] connectorKinds = Enum.GetValues<ConnectorKind>();
        AnchorSide[] sides = Enum.GetValues<AnchorSide>();

        ImmutableList<Shape> shapes = [.. kinds.Select((kind, index) => (Shape)new GeometricShape
        {
            Id = $"s{index}",
            X = (index % 5) * 160.25,
            Y = (index / 5) * 120.5,
            Width = 120 + index,
            Height = 60 + index,
            Rotation = index * 7.5,
            Color = colors[index % colors.Length],
            Pinned = index % 3 == 0,
            Kind = kind,
            CornerRadius = kind == ShapeKind.Rectangle ? 12 : 0,
            Text = $"Shape {index}\nsecond line é",
            FontSize = 13 + index,
            FontFamily = index % 2 == 0 ? null : "DejaVu Serif",
        })];

        ImmutableList<Connector> connectors = [.. connectorKinds.Select((kind, index) => new Connector
        {
            Id = $"c{index}",
            Kind = kind,
            Routing = index % 2 == 0 ? ConnectorRouting.Bezier : ConnectorRouting.Straight,
            Source = ConnectorEnd.Attached($"s{index}", sides[index % sides.Length]),
            Target = index == 0
                ? ConnectorEnd.Free(new Point2D(-40.5, 300))
                : ConnectorEnd.Attached($"s{index + 1}", sides[(index + 2) % sides.Length]),
            Label = index == 1 ? "uses" : string.Empty,
            SourceLabel = index == 1 ? "1" : string.Empty,
            TargetLabel = index == 1 ? "0..*" : string.Empty,
            Color = colors[(index + 3) % colors.Length],
        })];

        return DiagramDocument.Empty with { Shapes = shapes, Connectors = connectors };
    }
}
