using System.Collections.Generic;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DocumentEditsTests
{
    private static readonly DiagramDocument Document = DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "a", X = 0, Y = 0 },
            new GeometricShape { Id = "b", X = 200, Y = 0, Pinned = true },
            new GeometricShape { Id = "c", X = 400, Y = 0 },
        ],
        Connectors =
        [
            new Connector { Id = "ab", Source = ConnectorEnd.Attached("a", AnchorSide.Right), Target = ConnectorEnd.Attached("b", AnchorSide.Left) },
            new Connector { Id = "bc", Source = ConnectorEnd.Attached("b", AnchorSide.Right), Target = ConnectorEnd.Attached("c", AnchorSide.Left) },
        ],
    };

    private static HashSet<string> Ids(params string[] ids) => [.. ids];

    [Fact]
    public void Move_SkipsPinnedShapes_AndRounds()
    {
        DiagramDocument moved = DocumentEdits.Move(Document, Ids("a", "b"), 1.125, 2.3333);

        Assert.Equal(1.13, moved.Shapes[0].X);
        Assert.Equal(2.33, moved.Shapes[0].Y);
        Assert.Same(Document.Shapes[1], moved.Shapes[1]);
        Assert.Same(Document.Shapes[2], moved.Shapes[2]);
    }

    [Fact]
    public void Delete_CascadesToTheAttachedConnectors()
    {
        DiagramDocument deleted = DocumentEdits.Delete(Document, Ids("a"));

        Assert.Equal(["b", "c"], deleted.Shapes.ConvertAll(shape => shape.Id));
        Assert.Equal(["bc"], deleted.Connectors.ConvertAll(connector => connector.Id));
    }

    [Fact]
    public void Delete_RemovesSelectedConnectors()
    {
        DiagramDocument deleted = DocumentEdits.Delete(Document, Ids("bc"));

        Assert.Equal(3, deleted.Shapes.Count);
        Assert.Equal(["ab"], deleted.Connectors.ConvertAll(connector => connector.Id));
    }

    [Fact]
    public void NoOps_ReturnTheSameInstance()
    {
        Assert.Same(Document, DocumentEdits.Move(Document, Ids("a"), 0, 0));
        Assert.Same(Document, DocumentEdits.Move(Document, Ids("b"), 10, 10));
        Assert.Same(Document, DocumentEdits.Move(Document, Ids("unknown"), 10, 10));
        Assert.Same(Document, DocumentEdits.Delete(Document, Ids("unknown")));
        Assert.Same(Document, DocumentEdits.ReplaceShape(Document, Document.Shapes[0] with { }));
        Assert.Same(Document, DocumentEdits.ReplaceShape(Document, new GeometricShape { Id = "unknown" }));
    }

    [Fact]
    public void ReplaceShape_KeepsItsPlaceInTheZOrder()
    {
        DiagramDocument replaced = DocumentEdits.ReplaceShape(Document, Document.Shapes[1] with { X = 5 });

        Assert.Equal(5, replaced.Shapes[1].X);
        Assert.Equal("b", replaced.Shapes[1].Id);
    }

    [Fact]
    public void Add_PutsTheShapeOnTop()
    {
        DiagramDocument added = DocumentEdits.Add(Document, new GeometricShape { Id = "d" });

        Assert.Equal("d", added.Shapes[^1].Id);
    }

    [Fact]
    public void ChangeShapes_ReplacesInPlace_AndKeepsTheOthers()
    {
        DiagramDocument changed = DocumentEdits.ChangeShapes(Document, shape => shape.Id == "b" ? null : shape with { Y = 7 });

        Assert.Equal(["a", "b", "c"], changed.Shapes.ConvertAll(shape => shape.Id));
        Assert.Equal([7, 0, 7], changed.Shapes.ConvertAll(shape => shape.Y));
        Assert.Same(Document.Shapes[1], changed.Shapes[1]);
        Assert.Same(Document.Connectors, changed.Connectors);
    }

    [Fact]
    public void ChangeShapes_WithNothingChanged_GivesTheSameDocument()
    {
        Assert.Same(Document, DocumentEdits.ChangeShapes(Document, _ => null));
        Assert.Same(Document, DocumentEdits.ChangeShapes(Document, shape => shape with { }));
    }
}
