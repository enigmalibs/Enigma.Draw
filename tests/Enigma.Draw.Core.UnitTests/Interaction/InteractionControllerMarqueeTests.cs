using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

/// <summary>
/// The rubber band over shapes and connectors: shapes win; a band holding no shape takes the connectors.
/// </summary>
public sealed class InteractionControllerMarqueeTests
{
    // a: (100, 100)–(220, 160); b: (400, 100)–(520, 160); c runs straight between them at y = 130.
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a", X = 100, Y = 100 }, new GeometricShape { Id = "b", X = 400, Y = 100 }],
            Connectors =
            [
                new Connector { Id = "c", Routing = ConnectorRouting.Straight, Source = ConnectorEnd.Attached("a", AnchorSide.Right), Target = ConnectorEnd.Attached("b", AnchorSide.Left) },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    public InteractionControllerMarqueeTests() => _session.Viewport.Size = new Size2D(800, 600);

    private DiagramEditor Editor => _session.Editor;

    private void Drag(double fromX, double fromY, double toX, double toY, InputModifiers modifiers = InputModifiers.None)
    {
        InteractionController controller = _session.Interaction;
        controller.OnPointerPressed(new PointerInput(new Point2D(fromX, fromY), PointerButton.Left, modifiers));
        controller.OnPointerMoved(new PointerInput(new Point2D((fromX + toX) / 2, (fromY + toY) / 2), PointerButton.None, modifiers));
        controller.OnPointerMoved(new PointerInput(new Point2D(toX, toY), PointerButton.None, modifiers));
        controller.OnPointerReleased(new PointerInput(new Point2D(toX, toY), PointerButton.Left, modifiers));
    }

    [Fact]
    public void ABandAroundShapesAndTheirConnector_SelectsOnlyTheShapes()
    {
        Drag(50, 50, 600, 250);

        Assert.Equal(["a", "b"], Editor.Selection.Order());
    }

    [Fact]
    public void ABandCrossingOnlyTheConnector_SelectsIt()
    {
        Drag(280, 80, 340, 200);

        Assert.Equal(["c"], Editor.Selection);
    }

    [Fact]
    public void ABandTouchingAShapeAndAConnectorEnd_SelectsTheShape()
    {
        Drag(380, 50, 600, 250);

        Assert.Equal(["b"], Editor.Selection);
    }

    [Fact]
    public void WithShift_TheBandsChoiceIsAddedToTheSelection()
    {
        Editor.Select(["a"]);
        Drag(280, 80, 340, 200, InputModifiers.Shift);
        Assert.Equal(["a", "c"], Editor.Selection.Order());

        Drag(380, 50, 600, 250, InputModifiers.Shift);
        Assert.Equal(["a", "b", "c"], Editor.Selection.Order());
    }

    [Fact]
    public void AnEmptyBand_ClearsTheSelection()
    {
        Editor.Select(["a", "c"]);

        Drag(600, 400, 700, 500);

        Assert.Empty(Editor.Selection);
    }
}
