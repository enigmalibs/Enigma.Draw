using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class PaletteViewModelUmlTests
{
    private readonly ActiveSession _active = new();
    private readonly PaletteViewModel _palette;
    private readonly DiagramSession _session = new(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance);
    private TextEditTarget? _asked;

    public PaletteViewModelUmlTests()
    {
        _palette = new PaletteViewModel(_active, new FakeIconPicker());
        _session.Viewport.Size = new Size2D(800, 600);
        _active.Current = _session;
        _session.Interaction.TextEditRequested += (_, target) => _asked = target;
    }

    private PaletteItemViewModel Item(string key) => _palette.Categories.SelectMany(category => category.Items).Single(item => item.Template.Key == key);

    [Fact]
    public void PlacingAClass_OpensItsNameForTyping()
    {
        Item("uml-class").PlaceCommand.Execute(null);
        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(300, 200), PointerButton.Left));

        Shape added = Assert.Single(_session.Editor.Document.Shapes);
        Assert.Equal(new TextEditTarget(added.Id, TextEditPart.UmlName), _asked);
    }

    [Fact]
    public void AddingAnEnumerationHere_OpensItsNameToo()
    {
        Item("uml-enumeration").AddHereCommand.Execute(null);

        Assert.Equal(TextEditPart.UmlName, _asked?.Part);
    }

    [Fact]
    public void PlacingANote_DoesNot()
    {
        Item("uml-note").PlaceCommand.Execute(null);
        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(300, 200), PointerButton.Left));

        Assert.Null(_asked);
    }
}
