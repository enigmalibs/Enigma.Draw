using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorStyleTests
{
    private static DiagramEditor Editor() => new(DiagramDocument.Empty with
    {
        Shapes =
        [
            new GeometricShape { Id = "r", Kind = ShapeKind.Rectangle, Width = 120, Height = 60 },
            new GeometricShape { Id = "e", Kind = ShapeKind.Ellipse, Color = ShapeColor.Red },
        ],
        Connectors = [new Connector { Id = "c", Source = ConnectorEnd.Attached("r", AnchorSide.Right), Target = ConnectorEnd.Attached("e", AnchorSide.Left) }],
    });

    [Fact]
    public void SetColor_OnAMixedSelection_IsOneUndoStep()
    {
        DiagramEditor editor = Editor();
        editor.SelectAll();

        Assert.True(editor.SetColor(ShapeColor.Blue));

        Assert.All(editor.Document.Shapes, shape => Assert.Equal(ShapeColor.Blue, shape.Color));
        Assert.Equal(ShapeColor.Blue, editor.Document.Connectors[0].Color);
        editor.Undo();
        Assert.Equal(ShapeColor.Default, editor.Document.Shapes[0].Color);
        Assert.Equal(ShapeColor.Red, editor.Document.Shapes[1].Color);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void SetColor_ToTheCurrentColour_ChangesNothing()
    {
        DiagramEditor editor = Editor();
        editor.Select(["e"]);

        Assert.False(editor.SetColor(ShapeColor.Red));
        Assert.False(editor.CanUndo);
    }

    [Theory]
    [InlineData(5, 60)]
    [InlineData(double.NaN, 60)]
    [InlineData(double.PositiveInfinity, 60)]
    public void UpdateShape_RefusesATooSmallSizeAndNonFiniteValues(double width, double height)
    {
        DiagramEditor editor = Editor();

        Assert.False(editor.UpdateShape("r", shape => shape with { Width = width, Height = height }));
        Assert.Equal(120, editor.Document.Shapes[0].Width);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void UpdateShape_RoundsAndNormalizes()
    {
        DiagramEditor editor = Editor();

        Assert.True(editor.UpdateShape("r", shape => shape with { X = 10.456, Rotation = -90 }));

        Assert.Equal(10.46, editor.Document.Shapes[0].X);
        Assert.Equal(270, editor.Document.Shapes[0].Rotation);
    }

    [Theory]
    [InlineData(12, 12)]
    [InlineData(500, 30)]
    [InlineData(-3, 0)]
    public void SetCornerRadius_IsClampedToHalfTheShorterSide(double radius, double expected)
    {
        DiagramEditor editor = Editor();
        editor.SelectAll();

        editor.SetCornerRadius(radius);

        Assert.Equal(expected, ((GeometricShape)editor.Document.Shapes[0]).CornerRadius);
    }

    [Fact]
    public void SetCornerRadius_ChangesOnlyRectangles()
    {
        DiagramEditor editor = Editor();
        editor.Select(["e"]);

        Assert.False(editor.SetCornerRadius(10));
        Assert.Equal(0, ((GeometricShape)editor.Document.Shapes[1]).CornerRadius);
    }

    [Fact]
    public void SetText_IsOneStep_AndANoOpWhenUnchanged()
    {
        DiagramEditor editor = Editor();

        Assert.True(editor.SetText("r", "Hello"));
        Assert.False(editor.SetText("r", "Hello"));

        Assert.Equal("Hello", ((GeometricShape)editor.Document.Shapes[0]).Text);
        editor.Undo();
        Assert.False(editor.CanUndo);
    }
}
