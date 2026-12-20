using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class InspectorViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly InspectorViewModel _inspector;
    private readonly DiagramEditor _editor;

    public InspectorViewModelTests()
    {
        _inspector = new InspectorViewModel(_active, new ArrangeCommandsViewModel(_active));
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with
            {
                Shapes =
                [
                    new GeometricShape { Id = "r", X = 10, Y = 20, Width = 120, Height = 60, Rotation = 30, Text = "Hi", CornerRadius = 4 },
                    new GeometricShape { Id = "e", Kind = ShapeKind.Ellipse, Color = ShapeColor.Red },
                    new GeometricShape { Id = "f", Kind = ShapeKind.Ellipse, Color = ShapeColor.Red },
                ],
            }),
            ApproximateTextMeasurer.Instance);
        _active.Current = session;
        _editor = session.Editor;
    }

    private Shape R => _editor.Document.Shapes[0];

    [Fact]
    public void WithNothingSelected_ItSaysSo()
    {
        Assert.False(_inspector.HasSelection);
        Assert.Equal("No selection", _inspector.Heading);
        Assert.Null(_inspector.Width);
    }

    [Fact]
    public void ItReflectsASingleShape()
    {
        _editor.Select(["r"]);

        Assert.Equal("Rounded rectangle", _inspector.Heading);
        Assert.True(_inspector.IsSingleShape);
        Assert.Equal(10, _inspector.X);
        Assert.Equal(20, _inspector.Y);
        Assert.Equal(120, _inspector.Width);
        Assert.Equal(60, _inspector.Height);
        Assert.Equal(30, _inspector.Rotation);
        Assert.Equal("Hi", _inspector.Text);
        Assert.True(_inspector.ShowCornerRadius);
        Assert.Equal(4, _inspector.CornerRadius);
    }

    [Fact]
    public void SettingTheWidth_ChangesTheDocument_AndUndoesInOneStep()
    {
        _editor.Select(["r"]);

        _inspector.Width = 200;

        Assert.Equal(200, R.Width);
        _editor.Undo();
        Assert.Equal(120, R.Width);
        Assert.Equal(120, _inspector.Width);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void AnInvalidWidth_LeavesTheDocument_AndTheFieldSnapsBack()
    {
        _editor.Select(["r"]);
        List<string?> changed = [];
        _inspector.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _inspector.Width = 2;

        Assert.Equal(120, R.Width);
        Assert.Equal(120, _inspector.Width);
        Assert.Contains(nameof(InspectorViewModel.Width), changed);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void MovingOnTheCanvas_UpdatesTheFields()
    {
        _editor.Select(["r"]);

        _editor.MoveSelection(5, 5);

        Assert.Equal(15, _inspector.X);
        Assert.Equal(25, _inspector.Y);
    }

    [Fact]
    public void ASwatch_Recolours()
    {
        _editor.Select(["r", "e"]);

        _inspector.Colors.Single(swatch => swatch.Color == ShapeColor.Green).SelectCommand.Execute(null);

        Assert.Equal(ShapeColor.Green, R.Color);
        Assert.Equal(ShapeColor.Green, _editor.Document.Shapes[1].Color);
    }

    [Fact]
    public void IsCurrent_IsSetForAUniformSelection_AndForNoneWhenMixed()
    {
        _editor.Select(["e", "f"]);
        Assert.Equal([ShapeColor.Red], _inspector.Colors.Where(swatch => swatch.IsCurrent).Select(swatch => swatch.Color));

        _editor.Select(["r", "e"]);
        Assert.DoesNotContain(_inspector.Colors, swatch => swatch.IsCurrent);
    }

    [Fact]
    public void SeveralShapes_HideTheSingleShapeFields()
    {
        _editor.Select(["r", "e", "f"]);

        Assert.Equal("3 shapes", _inspector.Heading);
        Assert.False(_inspector.IsSingleShape);
        Assert.True(_inspector.IsMultipleShapes);
        Assert.Null(_inspector.Width);
        Assert.False(_inspector.ShowText);
    }

    [Fact]
    public void TextAndCornerRadius_WriteThrough()
    {
        _editor.Select(["r"]);

        _inspector.Text = "Changed";
        _inspector.CornerRadius = 100;

        Assert.Equal("Changed", ((GeometricShape)R).Text);
        Assert.Equal(30, ((GeometricShape)R).CornerRadius);
        Assert.Equal(30, _inspector.CornerRadius);
    }

    [Fact]
    public void APinnedShape_HasItsGeometryLocked()
    {
        _editor.Select(["r"]);
        Assert.True(_inspector.IsGeometryEditable);
        Assert.False(_inspector.IsPinned);

        _inspector.Arrange.TogglePinCommand.Execute(null);

        Assert.True(_inspector.IsPinned);
        Assert.False(_inspector.IsGeometryEditable);
        _inspector.Width = 300;
        Assert.Equal(120, R.Width);
    }
}
