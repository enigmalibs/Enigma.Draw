using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramFragmentTests
{
    internal static readonly DiagramDocument Document = DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", X = 0, Y = 0 },
            new GeometricShape { Id = "b", X = 200, Y = 0 },
            new GeometricShape { Id = "c", X = 400, Y = 0 },
        ],
        Connectors =
        [
            new Connector { Id = "ab", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
            new Connector { Id = "bc", Source = ConnectorEnd.Attached("b"), Target = ConnectorEnd.Attached("c") },
            new Connector { Id = "free", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Free(new Point2D(50, 300)) },
        ],
    };

    private static string[] Ids(DiagramDocument document) => [.. document.Shapes.Select(shape => shape.Id), .. document.Connectors.Select(connector => connector.Id)];

    [Fact]
    public void Extract_KeepsZOrder_AndTheConnectorsBetweenSelectedShapes()
        => Assert.Equal(["a", "b", "ab"], Ids(DiagramFragment.Extract(Document, new HashSet<string> { "b", "a" })));

    [Fact]
    public void Extract_KeepsASelectedConnectorWithAFreeEnd()
        => Assert.Equal(["a", "b", "ab", "free"], Ids(DiagramFragment.Extract(Document, new HashSet<string> { "b", "a", "free" })));

    [Fact]
    public void Extract_DropsAConnectorWithAnEndOnAShapeLeftOut_EvenWhenSelected()
        => Assert.Equal(["a", "free"], Ids(DiagramFragment.Extract(Document, new HashSet<string> { "a", "ab", "bc", "free" })));

    [Fact]
    public void Extract_OfAConnectorAlone_KeepsItOnlyWhenBothEndsQualify()
    {
        Assert.Empty(Ids(DiagramFragment.Extract(Document, new HashSet<string> { "ab" })));
        Assert.Equal(["a", "free"], Ids(DiagramFragment.Extract(Document, new HashSet<string> { "a", "free" })));
    }

    [Fact]
    public void Paste_RenewsEveryId_RemapsEnds_AndOffsets()
    {
        DiagramDocument fragment = DiagramFragment.Extract(Document, new HashSet<string> { "a", "b", "free" });
        int next = 0;

        (DiagramDocument pasted, var newIds) = DiagramFragment.Paste(Document, fragment, new Point2D(20, 30), () => $"n{++next}");

        Assert.Equal(["n1", "n2", "n3", "n4"], newIds.Order());
        Assert.Equal(5, pasted.Shapes.Count);
        Assert.Equal(new Point2D(20, 30), new Point2D(pasted.Shapes[3].X, pasted.Shapes[3].Y));
        Assert.Equal(new Point2D(220, 30), new Point2D(pasted.Shapes[4].X, pasted.Shapes[4].Y));

        Connector ab = pasted.Connectors[3];
        Assert.Equal(("n1", "n2"), (ab.Source.ShapeId, ab.Target.ShapeId));
        Connector free = pasted.Connectors[4];
        Assert.Equal("n1", free.Source.ShapeId);
        Assert.Equal(new Point2D(70, 330), free.Target.Point);

        Assert.Equal(Document.Shapes, pasted.Shapes.Take(3));
    }
}
