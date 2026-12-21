using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class EditCommandsClipboardTests
{
    private readonly ActiveSession _active = new();
    private readonly FakeClipboardService _clipboard = new();
    private readonly StatusMessages _status = new();
    private readonly EditCommandsViewModel _edit;

    public EditCommandsClipboardTests() => _edit = new EditCommandsViewModel(_active, _clipboard, _status);

    private static DiagramSession Session(params Shape[] shapes)
    {
        DiagramSession session = new(new DiagramEditor(DiagramDocument.Empty with { Shapes = [.. shapes] }), ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);

        return session;
    }

    [Fact]
    public async Task CopyThenPasteInAnotherTab_AddsTheShapes()
    {
        DiagramSession first = Session(new GeometricShape { Id = "a", Text = "Copied" });
        DiagramSession second = Session();
        _active.Current = first;
        first.Editor.Select(["a"]);

        await _edit.CopyCommand.ExecuteAsync(null);
        _active.Current = second;
        await _edit.PasteCommand.ExecuteAsync(null);

        GeometricShape pasted = Assert.IsType<GeometricShape>(Assert.Single(second.Editor.Document.Shapes));
        Assert.Equal("Copied", pasted.Text);
        Assert.Equal([pasted.Id], second.Editor.Selection);
        Assert.Single(first.Editor.Document.Shapes);
    }

    [Fact]
    public async Task Cut_RemovesTheShapes_OnceTheClipboardHoldsThem()
    {
        DiagramSession session = Session(new GeometricShape { Id = "a" });
        _active.Current = session;
        session.Editor.Select(["a"]);

        await _edit.CutCommand.ExecuteAsync(null);

        Assert.Empty(session.Editor.Document.Shapes);
        Assert.Single(_clipboard.Texts);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARefusingClipboard_IsToldInTheStatusBar_AndACutDeletesNothing(bool external)
    {
        DiagramSession session = Session(new GeometricShape { Id = "a" });
        _active.Current = session;
        session.Editor.Select(["a"]);
        _clipboard.Throws = external ? new ExternalException("held open") : new InvalidOperationException("no clipboard");

        await _edit.CutCommand.ExecuteAsync(null);
        Assert.Equal(EditCommandsViewModel.ClipboardUnavailable, _status.Current);
        Assert.Single(session.Editor.Document.Shapes);

        _status.Show(null);
        await _edit.PasteCommand.ExecuteAsync(null);
        Assert.Equal(EditCommandsViewModel.ClipboardUnavailable, _status.Current);
    }

    [Fact]
    public async Task PastingOtherText_SaysNothingToPaste()
    {
        DiagramSession session = Session();
        _active.Current = session;
        _clipboard.Text = "some words";

        await _edit.PasteCommand.ExecuteAsync(null);

        Assert.Equal(EditCommandsViewModel.NothingToPaste, _status.Current);
        Assert.Empty(session.Editor.Document.Shapes);
    }

    [Fact]
    public async Task PasteHere_CentresOnTheContextPoint()
    {
        DiagramSession session = Session(new GeometricShape { Id = "a" });
        _active.Current = session;
        session.Editor.Select(["a"]);
        await _edit.CopyCommand.ExecuteAsync(null);

        session.Interaction.OnPointerPressed(new Core.Interaction.PointerInput(new Point2D(500, 400), Core.Interaction.PointerButton.Right));
        session.Interaction.OnPointerReleased(new Core.Interaction.PointerInput(new Point2D(500, 400), Core.Interaction.PointerButton.Right));
        await _edit.PasteHereCommand.ExecuteAsync(null);

        Assert.Equal(new Point2D(500, 400), session.Editor.Document.Shapes[^1].Center);
    }

    [Fact]
    public void TheCommands_NeedASelection_OrADocument()
    {
        Assert.False(_edit.CopyCommand.CanExecute(null));
        Assert.False(_edit.PasteCommand.CanExecute(null));

        DiagramSession session = Session(new GeometricShape { Id = "a" });
        _active.Current = session;
        Assert.True(_edit.PasteCommand.CanExecute(null));
        Assert.False(_edit.DuplicateCommand.CanExecute(null));

        session.Editor.Select(["a"]);
        Assert.True(_edit.CutCommand.CanExecute(null));
        Assert.True(_edit.DuplicateCommand.CanExecute(null));
        Assert.True(_edit.EditTextCommand.CanExecute(null));

        _edit.DuplicateCommand.Execute(null);
        Assert.Equal(2, session.Editor.Document.Shapes.Count);
    }
}
