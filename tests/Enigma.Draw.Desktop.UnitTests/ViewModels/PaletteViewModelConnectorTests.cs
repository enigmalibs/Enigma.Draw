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
        Assert.False(Item(ConnectorKind.Line).SelectCommand.CanExecute(null));
        Assert.False(_palette.SelectRoutingCommand.CanExecute(ConnectorRouting.Straight));
    }

    [Fact]
    public void ChoosingAKind_SetsTheActiveKind_AndIsActiveFollows()
    {
        _active.Current = _session;
        Assert.True(Item(ConnectorKind.Arrow).IsActive);
        Assert.True(_palette.IsBezier);

        Item(ConnectorKind.Composition).SelectCommand.Execute(null);

        Assert.Equal(ConnectorKind.Composition, _session.ActiveConnectorKind);
        Assert.True(Item(ConnectorKind.Composition).IsActive);
        Assert.False(Item(ConnectorKind.Arrow).IsActive);
        Assert.False(_session.Editor.CanUndo);
    }

    [Fact]
    public void ChoosingAKindOrRouting_ConvertsTheSelectedConnectors()
    {
        _active.Current = _session;
        _session.Editor.Select(["c2"]);

        Item(ConnectorKind.Inheritance).SelectCommand.Execute(null);
        _palette.SelectRoutingCommand.Execute(ConnectorRouting.Straight);

        Assert.Equal(ConnectorKind.Arrow, _session.Editor.Document.Connectors[0].Kind);
        Assert.Equal(ConnectorKind.Inheritance, _session.Editor.Document.Connectors[1].Kind);
        Assert.Equal(ConnectorRouting.Straight, _session.Editor.Document.Connectors[1].Routing);
        Assert.Equal(ConnectorRouting.Straight, _session.ActiveRouting);
        Assert.True(_palette.IsStraight);
        Assert.False(_palette.IsBezier);
    }

    [Fact]
    public void TheMarks_FollowTheDocumentShown()
    {
        DiagramSession other = new(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance) { ActiveConnectorKind = ConnectorKind.Dependency };
        _active.Current = _session;

        _active.Current = other;
        Assert.True(Item(ConnectorKind.Dependency).IsActive);

        _session.ActiveConnectorKind = ConnectorKind.Line;
        Assert.False(Item(ConnectorKind.Line).IsActive);

        other.ActiveConnectorKind = ConnectorKind.Line;
        Assert.True(Item(ConnectorKind.Line).IsActive);
    }
}
