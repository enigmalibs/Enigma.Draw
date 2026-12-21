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
    public void WithoutASession_PlacingIsDisabled()
    {
        Assert.False(_palette.Categories[0].Items[0].PlaceCommand.CanExecute(null));
        Assert.False(_palette.BeginPlacement(_palette.Categories[0].Items[0].Template));
    }

    [Fact]
    public void Placing_AddsNothing_UntilTheCanvasIsClicked_ThenAddsTheShapeThere()
    {
        DiagramSession session = Open();
        PaletteItemViewModel ellipse = Item("ellipse");

        Assert.True(ellipse.PlaceCommand.CanExecute(null));
        ellipse.PlaceCommand.Execute(null);

        Assert.Empty(session.Editor.Document.Shapes);
        Assert.True(ellipse.IsPlacing);

        session.Interaction.OnPointerPressed(new PointerInput(new Point2D(200, 150), PointerButton.Left));

        Shape added = Assert.Single(session.Editor.Document.Shapes);
        Assert.Equal(new Point2D(200, 150), added.Center);
        Assert.Equal(ShapeKind.Ellipse, ((GeometricShape)added).Kind);
        Assert.Equal([added.Id], session.Editor.Selection);
        Assert.False(ellipse.IsPlacing);
    }

    [Fact]
    public void OnlyTheEntryBeingPlaced_IsMarked_AndAClickOnItAgainGivesUp()
    {
        DiagramSession session = Open();

        Item("ellipse").PlaceCommand.Execute(null);
        Item("rectangle").PlaceCommand.Execute(null);

        Assert.Equal(["rectangle"], _palette.Categories.SelectMany(category => category.Items).Where(item => item.IsPlacing).Select(item => item.Template.Key));

        Item("rectangle").PlaceCommand.Execute(null);

        Assert.False(session.Interaction.IsToolArmed);
        Assert.DoesNotContain(_palette.Categories.SelectMany(category => category.Items), item => item.IsPlacing);
    }

    [Fact]
    public void SwitchingTabs_ShowsTheModeOfTheTabShown()
    {
        DiagramSession first = Open();
        Item("ellipse").PlaceCommand.Execute(null);

        DiagramSession second = Open();
        Assert.False(Item("ellipse").IsPlacing);

        _active.Current = first;
        Assert.True(Item("ellipse").IsPlacing);
        Assert.False(second.Interaction.IsToolArmed);
    }

    [Fact]
    public void AddHere_StillAddsAtTheContextPoint()
    {
        DiagramSession session = Open();

        Item("ellipse").AddHereCommand.Execute(null);

        Assert.Equal(new Point2D(400, 300), Assert.Single(session.Editor.Document.Shapes).Center);
    }

    private PaletteItemViewModel Item(string key) => _palette.Categories.SelectMany(category => category.Items).Single(item => item.Template.Key == key);

    private DiagramSession Open()
    {
        DiagramSession session = new(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);
        _active.Current = session;

        return session;
    }
}
