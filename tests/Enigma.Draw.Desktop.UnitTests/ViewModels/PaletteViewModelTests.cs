using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class PaletteViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly PaletteViewModel _palette;

    public PaletteViewModelTests() => _palette = new PaletteViewModel(_active, new FakeIconPicker());

    [Fact]
    public void TheCategories_AreStandardFlowchartAndUml_WithEveryEntry()
    {
        Assert.Equal(["Standard", "Flowchart", "UML"], _palette.Categories.Select(category => category.Name));
        Assert.Equal(9, _palette.Categories[0].Items.Count);
        Assert.Equal(10, _palette.Categories[1].Items.Count);
        Assert.Equal(5, _palette.Categories[2].Items.Count);
        Assert.Equal("Decision", _palette.Categories[1].Items[2].DisplayName);
    }

    [Fact]
    public void WithoutASession_AddingIsDisabled()
        => Assert.False(_palette.Categories[0].Items[0].AddCommand.CanExecute(null));

    [Fact]
    public void Adding_PutsTheShapeInTheMiddleOfTheView_Selected()
    {
        DiagramSession session = new(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);
        _active.Current = session;
        PaletteItemViewModel ellipse = _palette.Categories[0].Items.Single(item => item.Template.Key == "ellipse");

        Assert.True(ellipse.AddCommand.CanExecute(null));
        ellipse.AddCommand.Execute(null);

        Shape added = Assert.Single(session.Editor.Document.Shapes);
        Assert.Equal(new Point2D(400, 300), added.Center);
        Assert.Equal(ShapeKind.Ellipse, ((GeometricShape)added).Kind);
        Assert.Equal([added.Id], session.Editor.Selection);
    }
}
