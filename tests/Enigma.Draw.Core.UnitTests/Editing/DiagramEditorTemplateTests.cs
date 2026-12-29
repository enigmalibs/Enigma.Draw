using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class DiagramEditorTemplateTests
{
    private static readonly ShapeTemplate Rectangle = ShapeCatalog.Find("rectangle")!;

    [Fact]
    public void AddFromTemplate_CentresTheShape_SelectsIt_AsOneStep()
    {
        int next = 0;
        DiagramEditor editor = new(DiagramDocument.Empty, () => $"s{++next}");

        Shape shape = editor.AddFromTemplate(Rectangle, new Point2D(200, 100));

        Assert.Equal(new Rect2D(140, 70, 120, 60), shape.Bounds);
        Assert.Equal("s1", shape.Id);
        Assert.Equal(["s1"], editor.Selection);
        Assert.Same(shape, Assert.Single(editor.Document.Shapes));

        editor.Undo();
        Assert.Empty(editor.Document.Shapes);
        Assert.False(editor.CanUndo);
    }

    [Fact]
    public void AddingAtAnOccupiedPosition_Cascades()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);

        editor.AddFromTemplate(Rectangle, new Point2D(200, 100));
        editor.AddFromTemplate(Rectangle, new Point2D(200, 100));
        Shape third = editor.AddFromTemplate(Rectangle, new Point2D(200, 100));

        Assert.Equal(new Point2D(172, 102), new Point2D(third.X, third.Y));
        Assert.Equal(3, editor.Document.Shapes.Count);
    }
}
