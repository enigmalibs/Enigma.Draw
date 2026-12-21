using System.Threading.Tasks;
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

public sealed class PaletteViewModelIconTests
{
    private readonly ActiveSession _active = new();
    private readonly FakeIconPicker _picker = new();
    private readonly PaletteViewModel _palette;
    private readonly DiagramSession _session = new(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance);

    public PaletteViewModelIconTests()
    {
        _palette = new PaletteViewModel(_active, _picker);
        _session.Viewport.Size = new Size2D(800, 600);
    }

    [Fact]
    public void WithoutADocument_IconIsDisabled()
    {
        Assert.False(_palette.PlaceIconCommand.CanExecute(null));

        _active.Current = _session;
        Assert.True(_palette.PlaceIconCommand.CanExecute(null));
    }

    [Fact]
    public async Task Cancelling_ArmsNothing()
    {
        _active.Current = _session;

        Assert.False(await _palette.PlaceIconAsync());

        Assert.False(_session.Interaction.IsToolArmed);
        Assert.Single(_picker.Asked);
    }

    [Fact]
    public async Task AChoice_IsPlacedWhereTheCanvasIsClicked_Selected()
    {
        _active.Current = _session;
        _picker.Answer = new IconChoice("lightbulb", IconWeight.Duotone);

        Assert.True(await _palette.PlaceIconAsync());
        Assert.Empty(_session.Editor.Document.Shapes);
        Assert.True(_palette.IconButton.IsPlacing);

        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(132, 132), PointerButton.Left));

        IconShape icon = Assert.IsType<IconShape>(Assert.Single(_session.Editor.Document.Shapes));
        Assert.Equal("lightbulb", icon.Icon);
        Assert.Equal(IconWeight.Duotone, icon.Weight);
        Assert.Equal(new Rect2D(100, 100, 64, 64), icon.Bounds);
        Assert.Equal([icon.Id], _session.Editor.Selection);
        Assert.False(string.IsNullOrEmpty(icon.Id));
        Assert.False(_palette.IconButton.IsPlacing);
    }

    [Fact]
    public async Task WhileAnIconIsBeingPlaced_TheButtonGivesUp_WithoutAsking()
    {
        _active.Current = _session;
        _picker.Answer = new IconChoice("lightbulb", IconWeight.Regular);
        await _palette.PlaceIconAsync();

        Assert.False(await _palette.PlaceIconAsync());

        Assert.False(_session.Interaction.IsToolArmed);
        Assert.Single(_picker.Asked);
    }

    [Fact]
    public void TheStandardGroup_EndsWithTheIconButton()
    {
        Assert.IsType<PaletteIconButtonViewModel>(_palette.Categories[0].Entries[^1]);
        Assert.Equal(_palette.Categories[0].Items.Count + 1, _palette.Categories[0].Entries.Count);
        Assert.Null(_palette.Categories[1].IconButton);
    }
}
