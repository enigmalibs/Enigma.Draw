using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class ArrangeCommandsViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly ArrangeCommandsViewModel _arrange;

    public ArrangeCommandsViewModelTests() => _arrange = new ArrangeCommandsViewModel(_active);

    private DiagramEditor Open()
    {
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a", Rotation = 30 }] }),
            ApproximateTextMeasurer.Instance);
        _active.Current = session;

        return session.Editor;
    }

    [Fact]
    public void TheCommands_NeedASelectedShape()
    {
        Assert.False(_arrange.RotateClockwiseCommand.CanExecute(null));

        DiagramEditor editor = Open();
        Assert.False(_arrange.RotateClockwiseCommand.CanExecute(null));

        editor.Select(["a"]);
        Assert.True(_arrange.RotateClockwiseCommand.CanExecute(null));
        Assert.True(_arrange.RotateCounterClockwiseCommand.CanExecute(null));
        Assert.True(_arrange.ResetRotationCommand.CanExecute(null));
    }

    [Fact]
    public void EachCommand_Rotates()
    {
        DiagramEditor editor = Open();
        editor.Select(["a"]);

        _arrange.RotateClockwiseCommand.Execute(null);
        Assert.Equal(120, editor.Document.Shapes[0].Rotation);

        _arrange.RotateCounterClockwiseCommand.Execute(null);
        _arrange.RotateCounterClockwiseCommand.Execute(null);
        Assert.Equal(300, editor.Document.Shapes[0].Rotation);

        _arrange.ResetRotationCommand.Execute(null);
        Assert.Equal(0, editor.Document.Shapes[0].Rotation);
    }

    [Fact]
    public void TheStatusBar_DescribesASingleShape()
    {
        using Infrastructure.TempFolder folder = new();
        Enigma.Configuration.IConfig<Core.Settings.AppSettings> settings =
            Core.Settings.SettingsLoader.Load(folder.PathOf(Core.Settings.AppPaths.SettingsFileName)).Config;
        StatusBarViewModel status = new(new StatusMessages(), _active, new ViewCommandsViewModel(_active, settings, new Infrastructure.FakeSettingsWriter()));
        DiagramEditor editor = Open();

        editor.Select(["a"]);

        Assert.Equal("120 × 60 at 30°", status.SelectionText);
    }

    private DiagramEditor OpenRow()
    {
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with
            {
                Shapes =
                [
                    new GeometricShape { Id = "x", X = 0, Y = 0, Width = 100 },
                    new GeometricShape { Id = "y", X = 150, Y = 10, Width = 100 },
                    new GeometricShape { Id = "z", X = 400, Y = 80, Width = 100 },
                ],
            }),
            ApproximateTextMeasurer.Instance);
        _active.Current = session;

        return session.Editor;
    }

    [Fact]
    public void TheArrangeCommands_HaveTheirThresholds()
    {
        DiagramEditor editor = OpenRow();
        IEnumerable<CommunityToolkit.Mvvm.Input.RelayCommand> align =
            [_arrange.AlignLeftCommand, _arrange.AlignCenterCommand, _arrange.AlignRightCommand,
             _arrange.AlignTopCommand, _arrange.AlignMiddleCommand, _arrange.AlignBottomCommand];
        IEnumerable<CommunityToolkit.Mvvm.Input.RelayCommand> distribute = [_arrange.DistributeHorizontallyCommand, _arrange.DistributeVerticallyCommand];
        IEnumerable<CommunityToolkit.Mvvm.Input.RelayCommand> single = [_arrange.BringToFrontCommand, _arrange.SendToBackCommand, _arrange.TogglePinCommand];

        Assert.DoesNotContain(single, command => command.CanExecute(null));

        editor.Select(["x"]);
        Assert.All(single, command => Assert.True(command.CanExecute(null)));
        Assert.DoesNotContain(align, command => command.CanExecute(null));

        editor.Select(["x", "y"]);
        Assert.All(align, command => Assert.True(command.CanExecute(null)));
        Assert.DoesNotContain(distribute, command => command.CanExecute(null));

        editor.SelectAll();
        Assert.All(distribute, command => Assert.True(command.CanExecute(null)));
    }

    [Fact]
    public void EachArrangeCommand_IsOneUndoStep()
    {
        DiagramEditor editor = OpenRow();
        DiagramDocument original = editor.Document;
        editor.SelectAll();

        foreach (CommunityToolkit.Mvvm.Input.RelayCommand command in new[]
        {
            _arrange.AlignLeftCommand, _arrange.AlignCenterCommand, _arrange.AlignRightCommand, _arrange.AlignTopCommand,
            _arrange.AlignMiddleCommand, _arrange.AlignBottomCommand, _arrange.DistributeHorizontallyCommand,
            _arrange.DistributeVerticallyCommand, _arrange.BringToFrontCommand, _arrange.SendToBackCommand, _arrange.TogglePinCommand,
        })
        {
            editor.Select(command == _arrange.BringToFrontCommand || command == _arrange.SendToBackCommand ? ["y"] : ["x", "y", "z"]);
            command.Execute(null);
            Assert.NotSame(original, editor.Document);

            editor.Undo();
            Assert.Same(original, editor.Document);
            Assert.False(editor.CanUndo);
        }
    }

    [Fact]
    public void ThePinHeader_FollowsTheSelection()
    {
        DiagramEditor editor = OpenRow();
        editor.Select(["x"]);
        Assert.Equal("Pin", _arrange.PinHeader);

        _arrange.TogglePinCommand.Execute(null);
        Assert.Equal("Unpin", _arrange.PinHeader);

        editor.Select(["x", "y"]);
        Assert.Equal("Pin", _arrange.PinHeader);
        Assert.True(editor.Document.Shapes.Single(shape => shape.Id == "x").Pinned);
    }

    [Fact]
    public void TheConnectionPointCommands_NeedAConnectorOnASelectedShape_AndArrangeItsEnds()
    {
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with
            {
                Shapes = [new GeometricShape { Id = "a" }, new GeometricShape { Id = "b", X = 300 }, new GeometricShape { Id = "lone", Y = 400 }],
                Connectors = [new Connector { Id = "ab", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") }],
            }),
            ApproximateTextMeasurer.Instance);
        _active.Current = session;
        DiagramEditor editor = session.Editor;

        editor.Select(["lone"]);
        Assert.False(_arrange.DistributeConnectionPointsCommand.CanExecute(null));

        editor.Select(["a"]);
        Assert.True(_arrange.DistributeConnectionPointsCommand.CanExecute(null));
        Assert.True(_arrange.RegroupConnectionPointsCommand.CanExecute(null));
        Assert.True(_arrange.ResetConnectionPointsCommand.CanExecute(null));

        _arrange.RegroupConnectionPointsCommand.Execute(null);
        Assert.Equal(ConnectorEnd.Attached("a", AnchorSide.Right), editor.Document.Connectors[0].Source);

        _arrange.ResetConnectionPointsCommand.Execute(null);
        Assert.Equal(ConnectorEnd.Attached("a"), editor.Document.Connectors[0].Source);
    }
}
