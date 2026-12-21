using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class InspectorViewModelConnectorTests
{
    private readonly ActiveSession _active = new();
    private readonly InspectorViewModel _inspector;
    private readonly DiagramEditor _editor = new(DiagramDocument.Empty with
    {
        Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b", X = 300 }],
        Connectors =
        [
            new Connector { Id = "c1", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b"), SourceLabel = "1" },
            new Connector { Id = "c2", Kind = ConnectorKind.Line, Routing = ConnectorRouting.Straight, Source = ConnectorEnd.Attached("b"), Target = ConnectorEnd.Free(new Point2D(600, 400)) },
        ],
    });

    public InspectorViewModelConnectorTests()
    {
        _active.Current = new DiagramSession(_editor, ApproximateTextMeasurer.Instance);
        _inspector = new InspectorViewModel(_active, new ArrangeCommandsViewModel(_active), new FakeIconPicker(), new FakeFontCatalog());
    }

    private Connector C1 => _editor.Document.Connectors[0];

    [Fact]
    public void OneConnector_ShowsItsKindRoutingAndLabels()
    {
        _editor.Select(["c1"]);

        Assert.Equal("Connector", _inspector.Heading);
        Assert.True(_inspector.IsConnectorSelection);
        Assert.True(_inspector.IsSingleConnector);
        Assert.False(_inspector.HasShapes);
        Assert.Equal(ConnectorCatalog.Find(ConnectorKind.Arrow), _inspector.ConnectorKind);
        Assert.True(_inspector.IsBezier);
        Assert.False(_inspector.IsStraight);
        Assert.Equal(("", "1", ""), (_inspector.Label, _inspector.SourceLabel, _inspector.TargetLabel));
        Assert.True(_inspector.ReverseCommand.CanExecute(null));
    }

    [Fact]
    public void TheFields_WriteThrough()
    {
        _editor.Select(["c1"]);

        _inspector.ConnectorKind = ConnectorCatalog.Find(ConnectorKind.Aggregation);
        _inspector.IsStraight = true;
        _inspector.Label = "has";
        _inspector.TargetLabel = "0..*";

        Assert.Equal(ConnectorKind.Aggregation, C1.Kind);
        Assert.Equal(ConnectorRouting.Straight, C1.Routing);
        Assert.Equal(("has", "1", "0..*"), (C1.Label, C1.SourceLabel, C1.TargetLabel));
        Assert.True(_inspector.IsStraight);
        Assert.False(_inspector.IsBezier);
    }

    [Fact]
    public void TheRadioLeft_ChangesNothing()
    {
        _editor.Select(["c1"]);

        _inspector.IsStraight = false;

        Assert.Equal(ConnectorRouting.Bezier, C1.Routing);
        Assert.False(_editor.CanUndo);
    }

    [Fact]
    public void Reverse_TurnsTheConnectorRound()
    {
        _editor.Select(["c1"]);

        _inspector.ReverseCommand.Execute(null);

        Assert.Equal(ConnectorEnd.Attached("b"), C1.Source);
        Assert.Equal("1", C1.TargetLabel);
        Assert.Equal(("", ""), (_inspector.SourceLabel, C1.SourceLabel));
    }

    [Fact]
    public void SeveralConnectors_ShowWhatTheyShare_AndNoLabels()
    {
        _editor.Select(["c1", "c2"]);

        Assert.Equal("2 connectors", _inspector.Heading);
        Assert.True(_inspector.IsConnectorSelection);
        Assert.False(_inspector.IsSingleConnector);
        Assert.Null(_inspector.ConnectorKind);
        Assert.False(_inspector.IsBezier || _inspector.IsStraight);
        Assert.Null(_inspector.Label);

        _inspector.IsBezier = true;
        Assert.Equal(ConnectorRouting.Bezier, _editor.Document.Connectors[1].Routing);
    }

    [Fact]
    public void AMixedSelection_ShowsTheColoursOnly()
    {
        _editor.Select(["a", "b", "c1"]);

        Assert.Equal("3 elements", _inspector.Heading);
        Assert.True(_inspector.HasSelection);
        Assert.False(_inspector.IsConnectorSelection);
        Assert.False(_inspector.HasShapes);
        Assert.False(_inspector.IsMultipleShapes);
        Assert.False(_inspector.IsSingleShape);
    }
}
