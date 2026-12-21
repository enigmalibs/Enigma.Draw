using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class PaletteViewModelConnectorTests
{
    private readonly ActiveSession _active = new();
    private readonly PaletteViewModel _palette;
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b", X = 300 }],
            Connectors =
            [
                new Connector { Id = "c1", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
                new Connector { Id = "c2", Source = ConnectorEnd.Attached("b"), Target = ConnectorEnd.Attached("a") },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    public PaletteViewModelConnectorTests() => _palette = new PaletteViewModel(_active, new FakeIconPicker());

    private ConnectorItemViewModel Item(ConnectorKind kind) => _palette.ConnectorGroups.SelectMany(group => group.Items).Single(item => item.Kind == kind);

    [Fact]
    public void TheGroups_AreFiveStandardThenSevenUml()
    {
        Assert.Equal(["Standard", "UML"], _palette.ConnectorGroups.Select(group => group.Name));
        Assert.Equal([5, 7], _palette.ConnectorGroups.Select(group => group.Items.Count));
        Assert.Equal("Directed association", _palette.ConnectorGroups[1].Items[1].DisplayName);
    }

    [Fact]
    public void WithoutASession_NothingIsActive_AndNothingCanBeChosen()
    {
        Assert.DoesNotContain(_palette.ConnectorGroups.SelectMany(group => group.Items), item => item.IsActive);
        Assert.False(_palette.IsBezier || _palette.IsStraight);
        Assert.False(Item(ConnectorKind.Line).StartCommand.CanExecute(null));
        Assert.False(_palette.SelectRoutingCommand.CanExecute(ConnectorRouting.Straight));
        Assert.False(_palette.BeginConnector(ConnectorKind.Line));
    }

    [Fact]
    public void NothingIsMarked_UntilAKindIsArmed()
    {
        _active.Current = _session;

        Assert.DoesNotContain(_palette.ConnectorGroups.SelectMany(group => group.Items), item => item.IsActive);
        Assert.True(_palette.IsBezier);
    }

    [Fact]
    public void ChoosingAKind_ArmsTheConnectorTool_AndOnlyThatKindIsMarked()
    {
        _active.Current = _session;

        Item(ConnectorKind.Composition).StartCommand.Execute(null);

        Assert.Equal(ConnectorKind.Composition, _session.Interaction.ConnectorTool);
        Assert.Equal(ConnectorKind.Composition, _session.ActiveConnectorKind);
        Assert.Equal([ConnectorKind.Composition], _palette.ConnectorGroups.SelectMany(group => group.Items).Where(item => item.IsActive).Select(item => item.Kind));
        Assert.False(_session.Editor.CanUndo);

        Item(ConnectorKind.Composition).StartCommand.Execute(null);

        Assert.False(_session.Interaction.IsToolArmed);
        Assert.False(Item(ConnectorKind.Composition).IsActive);
    }

    [Fact]
    public void ChoosingAKind_LeavesTheSelectedConnectorsAsTheyAre()
    {
        _active.Current = _session;
        _session.Editor.Select(["c2"]);

        Item(ConnectorKind.Inheritance).StartCommand.Execute(null);

        Assert.All(_session.Editor.Document.Connectors, connector => Assert.Equal(ConnectorKind.Arrow, connector.Kind));
    }

    [Fact]
    public void ChoosingARouting_ConvertsTheSelectedConnectors()
    {
        _active.Current = _session;
        _session.Editor.Select(["c2"]);

        _palette.SelectRoutingCommand.Execute(ConnectorRouting.Straight);

        Assert.Equal(ConnectorRouting.Bezier, _session.Editor.Document.Connectors[0].Routing);
        Assert.Equal(ConnectorRouting.Straight, _session.Editor.Document.Connectors[1].Routing);
        Assert.Equal(ConnectorRouting.Straight, _session.ActiveRouting);
        Assert.True(_palette.IsStraight);
        Assert.False(_palette.IsBezier);
    }

    [Fact]
    public void TheMarks_FollowTheDocumentShown()
    {
        DiagramSession other = new(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance);
        other.Interaction.BeginConnectorTool(ConnectorKind.Dependency);
        _active.Current = _session;

        _active.Current = other;
        Assert.True(Item(ConnectorKind.Dependency).IsActive);

        _session.Interaction.BeginConnectorTool(ConnectorKind.Line);
        Assert.False(Item(ConnectorKind.Line).IsActive);

        other.Interaction.BeginConnectorTool(ConnectorKind.Line);
        Assert.True(Item(ConnectorKind.Line).IsActive);
        Assert.False(Item(ConnectorKind.Dependency).IsActive);
    }
}
