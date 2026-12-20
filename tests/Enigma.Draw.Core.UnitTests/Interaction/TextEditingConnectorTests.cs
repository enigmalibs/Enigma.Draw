using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class TextEditingConnectorTests
{
    // The connector runs straight from (220, 130) to (400, 130): its middle is (310, 130).
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a", X = 100, Y = 100 }, new GeometricShape { Id = "b", X = 400, Y = 100 }],
            Connectors = [new Connector { Id = "ab", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b"), Label = "uses" }],
        }),
        ApproximateTextMeasurer.Instance);

    private static readonly TextEditTarget Label = new("ab", TextEditPart.ConnectorLabel);

    public TextEditingConnectorTests() => _session.Viewport.Size = new Size2D(800, 600);

    [Fact]
    public void TheText_IsTheMiddleLabel_InABoxOnTheMiddleOfTheRoute()
    {
        Assert.Equal("uses", TextEditing.GetText(_session.Editor.Document, Label));
        Assert.Equal(new Rect2D(240, 116, 140, 28), TextEditing.GetWorldBounds(_session, Label));
    }

    [Fact]
    public void Commit_SetsTheLabel_InOneUndoStep_AndCloses()
    {
        Assert.Null(TextEditing.Commit(_session, Label, "calls", CommitReason.Tab));

        Assert.Equal("calls", _session.Editor.Document.Connectors[0].Label);
        _session.Editor.Undo();
        Assert.Equal("uses", _session.Editor.Document.Connectors[0].Label);
        Assert.False(_session.Editor.CanUndo);
    }

    [Fact]
    public void ADoubleClickOnAConnector_OrF2_AsksToEditItsLabel()
    {
        TextEditTarget? asked = null;
        _session.Interaction.TextEditRequested += (_, target) => asked = target;

        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(310, 131), PointerButton.Left, InputModifiers.None, 2));

        Assert.Equal(Label, asked);
        Assert.Equal(["ab"], _session.Editor.Selection);

        asked = null;
        _session.Interaction.OnPointerReleased(new PointerInput(new Point2D(310, 131), PointerButton.Left));
        Assert.True(_session.Interaction.RequestTextEdit());
        Assert.Equal(Label, asked);
    }
}
