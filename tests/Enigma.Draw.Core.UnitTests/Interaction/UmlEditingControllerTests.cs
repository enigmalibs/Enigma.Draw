using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class UmlEditingControllerTests
{
    // c: (100, 100)–(220, 192): name 100–132, attributes 132–180 (rows at 136 and 156), operations 180–192.
    // e: (400, 100): keyword and name 100–148, an empty literal compartment 148–160.
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes =
            [
                new UmlClassifierShape { Id = "c", X = 100, Y = 100, Attributes = [UmlMemberText.Parse("a: int"), UmlMemberText.Parse("b: int")] },
                new UmlClassifierShape { Id = "e", X = 400, Y = 100, Kind = UmlClassifierKind.Enumeration },
                new GeometricShape { Id = "g", X = 100, Y = 400 },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    private TextEditTarget? _asked;

    public UmlEditingControllerTests()
    {
        _session.Viewport.Size = new Size2D(800, 600);
        _session.Interaction.TextEditRequested += (_, target) => _asked = target;
    }

    private InteractionController Controller => _session.Interaction;

    private TextEditTarget? DoubleClick(Point2D at)
    {
        _asked = null;
        Controller.OnPointerPressed(new PointerInput(at, PointerButton.Left));
        Controller.OnPointerReleased(new PointerInput(at, PointerButton.Left));
        Controller.OnPointerPressed(new PointerInput(at, PointerButton.Left, InputModifiers.None, 2));
        Controller.OnPointerReleased(new PointerInput(at, PointerButton.Left));

        return _asked;
    }

    [Fact]
    public void ADoubleClick_EditsWhatIsUnderIt()
    {
        Assert.Equal(new TextEditTarget("c", TextEditPart.UmlName), DoubleClick(new Point2D(160, 118)));
        Assert.Equal(new TextEditTarget("c", TextEditPart.UmlAttribute, 1), DoubleClick(new Point2D(130, 166)));
        Assert.Equal(new TextEditTarget("c", TextEditPart.UmlOperation, -1, IsNew: true), DoubleClick(new Point2D(130, 186)));
        Assert.Equal(new TextEditTarget("e", TextEditPart.UmlLiteral, -1, IsNew: true), DoubleClick(new Point2D(430, 154)));
    }

    [Fact]
    public void F2_EditsTheName()
    {
        _session.Editor.Select(["c"]);

        Assert.True(Controller.RequestTextEdit());
        Assert.Equal(new TextEditTarget("c", TextEditPart.UmlName), _asked);
    }

    [Fact]
    public void TheAddHandles_ShowOnlyForOneSelectedClassifier()
    {
        _session.Editor.Select(["c"]);
        Assert.Equal(
            [new HandlePosition(HandleKind.AddAttribute, new Point2D(234, 156)), new HandlePosition(HandleKind.AddOperation, new Point2D(234, 186))],
            Controller.Handles.Where(handle => handle.Kind >= HandleKind.AddAttribute));
        Assert.DoesNotContain(Controller.Handles, handle => handle.Kind is HandleKind.Top or HandleKind.TopLeft or HandleKind.Bottom);

        _session.Editor.Select(["e"]);
        Assert.Equal([HandleKind.AddLiteral], Controller.Handles.Where(handle => handle.Kind >= HandleKind.AddAttribute).Select(handle => handle.Kind));

        _session.Editor.Select(["g"]);
        Assert.DoesNotContain(Controller.Handles, handle => handle.Kind >= HandleKind.AddAttribute);

        _session.Editor.Select(["c", "e"]);
        Assert.Empty(Controller.Handles);
    }

    [Fact]
    public void PressingAnAddHandle_AsksForANewRowInItsCompartment()
    {
        _session.Editor.Select(["c"]);

        Controller.OnPointerMoved(new PointerInput(new Point2D(234, 186), PointerButton.None));
        Assert.Equal(CursorKind.Hand, Controller.Cursor);
        Controller.OnPointerPressed(new PointerInput(new Point2D(234, 186), PointerButton.Left));

        Assert.Equal(new TextEditTarget("c", TextEditPart.UmlOperation, -1, IsNew: true), _asked);
        Assert.False(Controller.IsBusy);
    }
}
