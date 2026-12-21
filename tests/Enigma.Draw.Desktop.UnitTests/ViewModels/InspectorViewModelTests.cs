using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class InspectorViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly FakeIconPicker _iconPicker = new();
    private readonly InspectorViewModel _inspector;
    private readonly DiagramEditor _editor;

    public InspectorViewModelTests()
    {
        _inspector = new InspectorViewModel(_active, new ArrangeCommandsViewModel(_active), _iconPicker, new FakeFontCatalog());
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with
            {
                Shapes =
                [
                    new GeometricShape { Id = "r", X = 10, Y = 20, Width = 120, Height = 60, Rotation = 30, Text = "Hi", CornerRadius = 4 },
                    new GeometricShape { Id = "e", Kind = ShapeKind.Ellipse, Color = ShapeColor.Red },
                    new GeometricShape { Id = "f", Kind = ShapeKind.Ellipse, Color = ShapeColor.Red },
                    new IconShape { Id = "i", X = 300, Y = 300, Width = 64, Height = 64, Icon = "star" },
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
    public void SeveralShapes_HideTheSingleShapeFields_ButKeepTheGeometry()
    {
        _editor.Select(["r", "e", "f"]);

        Assert.Equal("3 shapes", _inspector.Heading);
        Assert.False(_inspector.IsSingleShape);
        Assert.True(_inspector.IsMultipleShapes);
        Assert.True(_inspector.IsGeometryVisible);
        Assert.Equal(120, _inspector.Width);
        Assert.Null(_inspector.Rotation);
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

    private IconShape Icon => (IconShape)_editor.Document.Shapes[3];

    [Fact]
    public void AnIcon_ShowsItsNameAndWeight_AndNoText()
    {
        _editor.Select(["i"]);

        Assert.Equal("Icon", _inspector.Heading);
        Assert.True(_inspector.ShowIcon);
        Assert.False(_inspector.ShowText);
        Assert.Equal("star", _inspector.IconName);
        Assert.Equal(IconWeight.Regular, _inspector.IconWeight);
    }

    [Fact]
    public async System.Threading.Tasks.Task ChangeIcon_PicksFromTheCurrentIcon_AndAppliesTheChoice()
    {
        _editor.Select(["i"]);
        _iconPicker.Answer = new IconChoice("heart", IconWeight.Fill);

        await _inspector.ChangeIconCommand.ExecuteAsync(null);

        Assert.Equal(new IconChoice("star", IconWeight.Regular), Assert.Single(_iconPicker.Asked));
        Assert.Equal("heart", Icon.Icon);
        Assert.Equal(IconWeight.Fill, Icon.Weight);
        Assert.Equal("heart", _inspector.IconName);
    }

    [Fact]
    public void TheWeight_WritesThrough()
    {
        _editor.Select(["i"]);

        _inspector.IconWeight = IconWeight.Bold;

        Assert.Equal(IconWeight.Bold, Icon.Weight);
    }

    [Fact]
    public void TypingAnIconsWidth_KeepsItSquare()
    {
        _editor.Select(["i"]);

        _inspector.Width = 100;

        Assert.Equal(100, Icon.Width);
        Assert.Equal(100, Icon.Height);
        Assert.Equal(100, _inspector.Height);
    }
}
