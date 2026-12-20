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
}
