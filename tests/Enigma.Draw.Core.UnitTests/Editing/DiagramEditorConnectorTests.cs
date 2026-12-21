using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorConnectorTests
{
    private readonly DiagramEditor _editor = new(DiagramDocument.Empty with
    {
        Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b", X = 300 }],
        Connectors =
        [
            new Connector { Id = "c1", Source = ConnectorEnd.Attached("a", AnchorSide.Right), Target = ConnectorEnd.Attached("b"), SourceLabel = "1", TargetLabel = "*" },
            new Connector { Id = "c2", Source = ConnectorEnd.Attached("b"), Target = ConnectorEnd.Free(new Point2D(500, 500)) },
            new Connector { Id = "c3", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
        ],
    });

    private Connector C(int index) => _editor.Document.Connectors[index];

    [Fact]
    public void KindAndRouting_ApplyToEverySelectedConnector_InOneUndoStepEach()
    {
        _editor.Select(["c1", "c2", "a"]);

        Assert.True(_editor.SetConnectorKind(ConnectorKind.Dependency));
        Assert.True(_editor.SetConnectorRouting(ConnectorRouting.Straight));

        Assert.Equal([ConnectorKind.Dependency, ConnectorKind.Dependency, ConnectorKind.Arrow], [C(0).Kind, C(1).Kind, C(2).Kind]);
        Assert.Equal([ConnectorRouting.Straight, ConnectorRouting.Straight, ConnectorRouting.Bezier], [C(0).Routing, C(1).Routing, C(2).Routing]);

        _editor.Undo();
        Assert.Equal(ConnectorRouting.Bezier, C(0).Routing);
        Assert.Equal(ConnectorKind.Dependency, C(0).Kind);
        _editor.Undo();
        Assert.Equal(ConnectorKind.Arrow, C(0).Kind);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void AChangeThatChangesNothing_IsNoUndoStep()
    {
        _editor.Select(["c1"]);

        Assert.False(_editor.SetConnectorKind(ConnectorKind.Arrow));
        Assert.False(_editor.SetConnectorRouting(ConnectorRouting.Bezier));
        _editor.Select(["a"]);
        Assert.False(_editor.ReverseConnectors());
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void Reverse_SwapsTheEnds_AndTheEndLabels()
    {
        _editor.Select(["c1"]);

        Assert.True(_editor.ReverseConnectors());

        Assert.Equal(ConnectorEnd.Attached("b"), C(0).Source);
        Assert.Equal(ConnectorEnd.Attached("a", AnchorSide.Right), C(0).Target);
        Assert.Equal(("*", "1"), (C(0).SourceLabel, C(0).TargetLabel));
        _editor.Undo();
        Assert.Equal("1", C(0).SourceLabel);
    }

    [Fact]
    public void Labels_ChangeOnlyThoseGiven_InOneUndoStep()
    {
        Assert.True(_editor.SetConnectorLabels("c1", "owns", null, "0..*"));

        Assert.Equal(("owns", "1", "0..*"), (C(0).Label, C(0).SourceLabel, C(0).TargetLabel));
        Assert.False(_editor.SetConnectorLabels("c1", null, null, null));
        Assert.False(_editor.SetConnectorLabels("missing", "x", null, null));

        _editor.Undo();
        Assert.Equal(string.Empty, C(0).Label);
        Assert.False(_editor.CanUndo);
    }
}
