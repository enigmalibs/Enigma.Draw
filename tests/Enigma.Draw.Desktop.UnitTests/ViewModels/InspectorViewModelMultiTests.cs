using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

/// <summary>
/// The Geometry section over several shapes: shared values show, different ones are empty, and a
/// value typed goes to every shape.
/// </summary>
public sealed class InspectorViewModelMultiTests
{
    private readonly ActiveSession _active = new();
    private readonly InspectorViewModel _inspector;
    private readonly DiagramEditor _editor;

    public InspectorViewModelMultiTests()
    {
        _inspector = new InspectorViewModel(_active, new ArrangeCommandsViewModel(_active), new FakeIconPicker(), new FakeFontCatalog());
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with
            {
                Shapes =
                [
                    new GeometricShape { Id = "r1", X = 10, Y = 20, Width = 120, Height = 60, Rotation = 30, CornerRadius = 4 },
                    new GeometricShape { Id = "r2", X = 200, Y = 20, Width = 120, Height = 80, Rotation = 30, CornerRadius = 4 },
                    new GeometricShape { Id = "e", Kind = ShapeKind.Ellipse, X = 400, Y = 20, Width = 120, Height = 60 },
                    new GeometricShape { Id = "p", X = 600, Y = 20, Pinned = true },
                    new IconShape { Id = "i", X = 300, Y = 300, Width = 64, Height = 64 },
                ],
                Connectors = [new Connector { Id = "c", Source = ConnectorEnd.Attached("r1"), Target = ConnectorEnd.Attached("r2") }],
            }),
            ApproximateTextMeasurer.Instance);
        _active.Current = session;
        _editor = session.Editor;
    }

    private Shape Shape(string id) => _editor.Document.Shapes.Single(shape => shape.Id == id);

    [Fact]
    public void SharedValues_Show_AndDifferentOnesAreEmpty()
    {
        _editor.Select(["r1", "r2"]);

        Assert.True(_inspector.IsGeometryVisible);
        Assert.True(_inspector.IsGeometryEditable);
        Assert.False(_inspector.IsSingleShape);
        Assert.Null(_inspector.X);
        Assert.Equal(20, _inspector.Y);
        Assert.Equal(120, _inspector.Width);
        Assert.Null(_inspector.Height);
        Assert.Equal(30, _inspector.Rotation);
        Assert.True(_inspector.ShowCornerRadius);
        Assert.Equal(4, _inspector.CornerRadius);
    }

    [Fact]
    public void AValue_GoesToEveryShape_AsOneUndoStep()
    {
        _editor.Select(["r1", "r2", "e"]);

        _inspector.Rotation = 90;
        _inspector.X = 50;

        Assert.All(new[] { "r1", "r2", "e" }, id => Assert.Equal(90, Shape(id).Rotation));
        Assert.All(new[] { "r1", "r2", "e" }, id => Assert.Equal(50, Shape(id).X));
        Assert.Equal(90, _inspector.Rotation);

        _editor.Undo();
        Assert.Equal(10, Shape("r1").X);
        Assert.Equal(90, Shape("r1").Rotation);
        _editor.Undo();
        Assert.Equal(30, Shape("r1").Rotation);
        Assert.Equal(0, Shape("e").Rotation);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void AnEmptyField_ChangesNothing()
    {
        _editor.Select(["r1", "r2"]);

        _inspector.Height = null;

        Assert.Equal(60, Shape("r1").Height);
        Assert.Equal(80, Shape("r2").Height);
        Assert.Null(_inspector.Height);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void TheCornerRadius_ShowsForRectanglesOnly_AndGoesToThemOnly()
    {
        _editor.Select(["r1", "e"]);
        Assert.True(_inspector.ShowCornerRadius);
        Assert.Equal(4, _inspector.CornerRadius);

        _inspector.CornerRadius = 10;

        Assert.Equal(10, ((GeometricShape)Shape("r1")).CornerRadius);
        Assert.Equal(0, ((GeometricShape)Shape("e")).CornerRadius);

        _editor.Select(["e", "i"]);
        Assert.False(_inspector.ShowCornerRadius);
        Assert.Null(_inspector.CornerRadius);
    }

    [Fact]
    public void APinnedShape_IsSkipped_AndAPinnedOnlySelectionIsLocked()
    {
        _editor.Select(["r1", "p"]);
        Assert.True(_inspector.IsGeometryEditable);

        _inspector.Y = 100;

        Assert.Equal(100, Shape("r1").Y);
        Assert.Equal(20, Shape("p").Y);

        _editor.Select(["p"]);
        Assert.True(_inspector.IsGeometryVisible);
        Assert.False(_inspector.IsGeometryEditable);
    }

    [Fact]
    public void AWidth_KeepsTheIconSquare_WhileTheOthersStretch()
    {
        _editor.Select(["e", "i"]);

        _inspector.Width = 100;

        Assert.Equal(100, Shape("e").Width);
        Assert.Equal(60, Shape("e").Height);
        Assert.Equal(100, Shape("i").Width);
        Assert.Equal(100, Shape("i").Height);
    }

    [Fact]
    public void AShapeAndAConnector_ShowNoGeometry()
    {
        _editor.Select(["r1", "c"]);

        Assert.False(_inspector.IsGeometryVisible);
        Assert.Null(_inspector.Width);

        _inspector.Width = 300;
        Assert.Equal(120, Shape("r1").Width);
    }

    [Fact]
    public void ARefusedValue_SnapsBack()
    {
        _editor.Select(["r1", "r2"]);

        _inspector.Width = 2;

        Assert.Equal(120, _inspector.Width);
        Assert.False(_editor.CanUndo);
    }
}
