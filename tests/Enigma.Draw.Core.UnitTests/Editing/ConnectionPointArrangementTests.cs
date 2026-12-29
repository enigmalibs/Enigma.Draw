using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class ConnectionPointArrangementTests
{
    // The hub h: (300, 300)–(420, 360). Above it l, m and r, left to right, each joined to h by an
    // automatic connector — listed out of order, and one with h as its target — so all three meet h's
    // top. "far" is joined to nothing.
    private static readonly DiagramDocument Hub = DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "h", X = 300, Y = 300 },
            new GeometricShape { Id = "l", X = 100, Y = 0 },
            new GeometricShape { Id = "m", X = 300, Y = 0 },
            new GeometricShape { Id = "r", X = 500, Y = 0 },
            new GeometricShape { Id = "far", X = 900, Y = 900 },
        ],
        Connectors =
        [
            new Connector { Id = "hr", Source = ConnectorEnd.Attached("h"), Target = ConnectorEnd.Attached("r") },
            new Connector { Id = "lh", Source = ConnectorEnd.Attached("l"), Target = ConnectorEnd.Attached("h") },
            new Connector { Id = "hm", Source = ConnectorEnd.Attached("h"), Target = ConnectorEnd.Attached("m") },
        ],
    };

    private static DiagramEditor EditorOf(DiagramDocument document, params string[] selection)
    {
        DiagramEditor editor = new(document, measurer: ApproximateTextMeasurer.Instance);
        editor.Select(selection);

        return editor;
    }

    private static ConnectorEnd End(DiagramEditor editor, string id, bool source)
    {
        Connector connector = editor.Document.Connectors.Single(candidate => candidate.Id == id);

        return source ? connector.Source : connector.Target;
    }

    [Fact]
    public void Distribute_SpreadsTheEndsOfASide_InTheOrderTheirOtherEndsLie()
    {
        DiagramEditor editor = EditorOf(Hub, "h");

        Assert.True(editor.ArrangeConnectionPoints(ConnectionPointArrangement.Distribute));

        Assert.Equal(ConnectorEnd.Attached("h", AnchorSide.Top, 0.25), End(editor, "lh", source: false));
        Assert.Equal(ConnectorEnd.Attached("h", AnchorSide.Top), End(editor, "hm", source: true));
        Assert.Equal(ConnectorEnd.Attached("h", AnchorSide.Top, 0.75), End(editor, "hr", source: true));
        Assert.Equal(ConnectorEnd.Attached("l"), End(editor, "lh", source: true));
    }

    [Fact]
    public void Distribute_IsOneUndoStep_AndAgainChangesNothing()
    {
        DiagramEditor editor = EditorOf(Hub, "h");

        editor.ArrangeConnectionPoints(ConnectionPointArrangement.Distribute);
        Assert.False(editor.ArrangeConnectionPoints(ConnectionPointArrangement.Distribute));

        editor.Undo();
        Assert.Equal(Hub.Connectors, editor.Document.Connectors);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void Regroup_GathersEveryEndAtTheMiddleOfItsSide()
    {
        DiagramEditor editor = EditorOf(Hub, "h");
        editor.ArrangeConnectionPoints(ConnectionPointArrangement.Distribute);

        Assert.True(editor.ArrangeConnectionPoints(ConnectionPointArrangement.Regroup));

        Assert.All(new[] { ("hr", true), ("lh", false), ("hm", true) }, end => Assert.Equal(ConnectorEnd.Attached("h", AnchorSide.Top), End(editor, end.Item1, end.Item2)));
    }

    [Fact]
    public void Automatic_GivesTheEndsBackTheirAdaptiveSides()
    {
        DiagramEditor editor = EditorOf(Hub, "h");
        editor.ArrangeConnectionPoints(ConnectionPointArrangement.Distribute);

        Assert.True(editor.ArrangeConnectionPoints(ConnectionPointArrangement.Automatic));

        Assert.Equal(Hub.Connectors, editor.Document.Connectors);
    }

    [Fact]
    public void EachSide_IsArrangedOnItsOwn_AndAFixedEndCountsOnItsSide()
    {
        DiagramDocument document = Hub with
        {
            Connectors = Hub.Connectors.Add(new Connector { Id = "hf", Source = ConnectorEnd.Attached("h", AnchorSide.Left, 0.9), Target = ConnectorEnd.Free(new Point2D(0, 500)) }),
        };
        DiagramEditor editor = EditorOf(document, "h");

        editor.ArrangeConnectionPoints(ConnectionPointArrangement.Distribute);

        Assert.Equal(ConnectorEnd.Attached("h", AnchorSide.Left), End(editor, "hf", source: true));
        Assert.Equal(ConnectorEnd.Attached("h", AnchorSide.Top, 0.25), End(editor, "lh", source: false));
    }

    [Fact]
    public void BetweenTwoSelectedShapes_BothEndsAreArranged()
    {
        DiagramEditor editor = EditorOf(Hub, "h", "m");

        editor.ArrangeConnectionPoints(ConnectionPointArrangement.Distribute);

        Assert.Equal(ConnectorEnd.Attached("m", AnchorSide.Bottom), End(editor, "hm", source: false));
        Assert.Equal(ConnectorEnd.Attached("h", AnchorSide.Top), End(editor, "hm", source: true));
    }

    [Fact]
    public void HasConnectionPoints_OnlyWhenAConnectorMeetsASelectedShape()
    {
        Assert.False(EditorOf(Hub).HasConnectionPoints);
        Assert.False(EditorOf(Hub, "far").HasConnectionPoints);
        Assert.True(EditorOf(Hub, "far", "l").HasConnectionPoints);
        Assert.False(EditorOf(Hub, "far").ArrangeConnectionPoints(ConnectionPointArrangement.Regroup));
    }
}
