using Enigma.Configuration;
using Enigma.Draw.Core;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class EditCommandsViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly EditCommandsViewModel _edit;

    public EditCommandsViewModelTests() => _edit = new EditCommandsViewModel(_active, new FakeClipboardService(), new StatusMessages());

    private DiagramEditor Open(params Shape[] shapes)
    {
        DiagramSession session = new(new DiagramEditor(DiagramDocument.Empty with { Shapes = [.. shapes] }), ApproximateTextMeasurer.Instance);
        _active.Current = session;

        return session.Editor;
    }

    [Fact]
    public void WithoutASession_EverythingIsDisabled()
    {
        Assert.False(_edit.UndoCommand.CanExecute(null));
        Assert.False(_edit.RedoCommand.CanExecute(null));
        Assert.False(_edit.DeleteCommand.CanExecute(null));
        Assert.False(_edit.SelectAllCommand.CanExecute(null));
    }

    [Fact]
    public void TheEnabledStates_FollowTheEditor()
    {
        DiagramEditor editor = Open(new GeometricShape { Id = "a" });
        Assert.True(_edit.SelectAllCommand.CanExecute(null));
        Assert.False(_edit.DeleteCommand.CanExecute(null));

        editor.Select(["a"]);
        Assert.True(_edit.DeleteCommand.CanExecute(null));

        editor.DeleteSelection();
        Assert.True(_edit.UndoCommand.CanExecute(null));
        Assert.False(_edit.RedoCommand.CanExecute(null));
        Assert.False(_edit.SelectAllCommand.CanExecute(null));
    }

    [Fact]
    public void SelectAllDeleteUndoRedo_RunOnTheActiveEditor()
    {
        DiagramEditor editor = Open(new GeometricShape { Id = "a" }, new GeometricShape { Id = "b" });

        _edit.SelectAllCommand.Execute(null);
        Assert.Equal(2, editor.Selection.Count);

        _edit.DeleteCommand.Execute(null);
        Assert.Empty(editor.Document.Shapes);
        Assert.True(editor.IsDirty);

        _edit.UndoCommand.Execute(null);
        Assert.Equal(2, editor.Document.Shapes.Count);
        Assert.False(editor.IsDirty);

        _edit.RedoCommand.Execute(null);
        Assert.Empty(editor.Document.Shapes);
    }

    [Fact]
    public void TheStatusBar_CountsTheSelection()
    {
        using TempFolder folder = new();
        IConfig<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName)).Config;
        StatusBarViewModel status = new(new StatusMessages(), _active, new ViewCommandsViewModel(_active, settings, new FakeSettingsWriter()));
        DiagramEditor editor = Open(new GeometricShape { Id = "a" }, new GeometricShape { Id = "b" }, new GeometricShape { Id = "c" });

        Assert.Equal(string.Empty, status.SelectionText);
        editor.SelectAll();
        Assert.Equal("3 selected", status.SelectionText);
    }
}
