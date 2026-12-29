using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramFragmentConnectorTests
{
    // a: (0, 0)–(120, 60); b: (200, 0)–(320, 60); c: (400, 0)–(520, 60).
    private static readonly DiagramDocument Document = DiagramFragmentTests.Document;

    private static Connector Only(DiagramDocument fragment, string id) => Assert.Single(fragment.Connectors, connector => connector.Id == id);

    [Fact]
    public void AnUnselectedConnector_ToAShapeLeftOut_IsLeftOut()
        => Assert.Empty(DiagramFragment.Extract(Document, new HashSet<string> { "a" }).Connectors);

    [Fact]
    public void AnEndOnAShapeLeftOut_BecomesAFreePoint_WhereTheConnectorMetIt()
    {
        Connector ab = Only(DiagramFragment.Extract(Document, new HashSet<string> { "a", "ab" }), "ab");

        Assert.Equal(ConnectorEnd.Attached("a"), ab.Source);
        Assert.Equal(ConnectorEnd.Free(new Point2D(200, 30)), ab.Target);
    }

    [Fact]
    public void AConnectorAlone_HasBothEndsFreed()
    {
        Connector bc = Only(DiagramFragment.Extract(Document, new HashSet<string> { "bc" }), "bc");

        Assert.Equal(ConnectorEnd.Free(new Point2D(320, 30)), bc.Source);
        Assert.Equal(ConnectorEnd.Free(new Point2D(400, 30)), bc.Target);
    }

    [Fact]
    public void AConnectorWithNoRoute_IsLeftOut()
    {
        DiagramDocument document = Document with
        {
            Connectors = [new Connector { Id = "ghost", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("missing") }],
        };

        Assert.Empty(DiagramFragment.Extract(document, new HashSet<string> { "a", "ghost" }).Connectors);
    }

    [Fact]
    public void Paste_RemapsAttachedEnds_AndMovesFreedOnes()
    {
        DiagramDocument fragment = DiagramFragment.Extract(Document, new HashSet<string> { "a", "ab" });
        int next = 0;

        (DiagramDocument pasted, _) = DiagramFragment.Paste(Document, fragment, new Point2D(20, 40), () => $"n{++next}");

        Connector copy = pasted.Connectors[^1];
        Assert.Equal("n2", copy.Id);
        Assert.Equal(ConnectorEnd.Attached("n1"), copy.Source);
        Assert.Equal(ConnectorEnd.Free(new Point2D(220, 70)), copy.Target);
    }

    [Fact]
    public void CopyAndPaste_OfConnectedShapes_KeepsTheirConnector()
    {
        int next = 0;
        DiagramEditor editor = new(Document, () => $"n{++next}");
        editor.Select(["a", "b"]);

        Assert.True(editor.Paste(editor.CopySelection()));

        Connector copy = editor.Document.Connectors[^1];
        Assert.Equal(4, editor.Document.Connectors.Count);
        Assert.Equal(["n1", "n2", "n3"], editor.Selection.Order());
        Assert.Equal(ConnectorEnd.Attached("n1"), copy.Source);
        Assert.Equal(ConnectorEnd.Attached("n2"), copy.Target);
        Assert.Contains(copy.Id, editor.Selection);
        Assert.Equal(2, editor.Document.Shapes.Skip(3).Count());
    }
}
