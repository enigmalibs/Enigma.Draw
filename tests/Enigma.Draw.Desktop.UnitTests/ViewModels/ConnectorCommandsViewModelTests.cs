using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class ConnectorCommandsViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly ConnectorCommandsViewModel _commands;
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b", X = 300 }],
            Connectors =
            [
                new Connector { Id = "c1", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") },
                new Connector { Id = "c2", Kind = ConnectorKind.Line, Source = ConnectorEnd.Attached("b"), Target = ConnectorEnd.Attached("a") },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    public ConnectorCommandsViewModelTests()
    {
        _commands = new ConnectorCommandsViewModel(_active);
        _active.Current = _session;
    }

    private DiagramEditor Editor => _session.Editor;

    [Fact]
    public void TheChoices_AreTheTwelveKinds_AndTheTwoRoutings()
    {
        Assert.Equal(12, _commands.KindChoices.Count);
        Assert.Equal("Double arrow", _commands.KindChoices[2].Header);
        Assert.Equal(["_Bezier", "_Straight"], _commands.RoutingChoices.Select(choice => choice.Header));
    }

    [Fact]
    public void WithoutSelectedConnectors_NothingIsMarked_OrEnabled()
    {
        Editor.Select(["a"]);

        Assert.DoesNotContain(_commands.KindChoices, choice => choice.IsCurrent);
        Assert.False(_commands.KindChoices[0].Command.CanExecute(null));
        Assert.False(_commands.ReverseCommand.CanExecute(null));
        Assert.False(_commands.EditLabelCommand.CanExecute(null));
    }

    [Fact]
    public void TheMarks_ShowWhatEverySelectedConnectorHas()
    {
        Editor.Select(["c1"]);
        Assert.Equal(["Arrow"], _commands.KindChoices.Where(choice => choice.IsCurrent).Select(choice => choice.Header));
        Assert.True(_commands.RoutingChoices[0].IsCurrent);

        Editor.Select(["c1", "c2"]);
        Assert.DoesNotContain(_commands.KindChoices, choice => choice.IsCurrent);
    }

    [Fact]
    public void AChoice_AppliesToTheSelectedConnectors()
    {
        Editor.Select(["c1", "c2"]);

        _commands.KindChoices[9].Command.Execute(null);
        _commands.RoutingChoices[1].Command.Execute(null);

        Assert.All(Editor.Document.Connectors, connector => Assert.Equal((ConnectorKind.Dependency, ConnectorRouting.Straight), (connector.Kind, connector.Routing)));
        Assert.True(_commands.KindChoices[9].IsCurrent);
    }

    [Fact]
    public void ReverseAndEditLabel_ActOnTheSelectedConnector()
    {
        TextEditTarget? asked = null;
        _session.Interaction.TextEditRequested += (_, target) => asked = target;
        Editor.Select(["c1"]);

        _commands.ReverseCommand.Execute(null);
        _commands.EditLabelCommand.Execute(null);

        Assert.Equal(ConnectorEnd.Attached("b"), Editor.Document.Connectors[0].Source);
        Assert.Equal(new TextEditTarget("c1", TextEditPart.ConnectorLabel), asked);

        Editor.Select(["c1", "c2"]);
        Assert.False(_commands.EditLabelCommand.CanExecute(null));
    }
}
