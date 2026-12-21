using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class InlineEditorTests(HeadlessAvaloniaFixture fixture)
{
    private static (Window Window, DiagramView View, DiagramSession Session) Show()
    {
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a", X = 50, Y = 50, Text = "Old" }] }),
            new AvaloniaTextMeasurer());
        DiagramView view = new() { DataContext = new DocumentTabViewModel(session, null, 1) };
        Window window = new() { Content = view, Width = 400, Height = 300 };
        window.Show();
        window.UpdateLayout();

        return (window, view, session);
    }

    private static void DoubleClick(Window window, Point at)
    {
        window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(at, MouseButton.Left, RawInputModifiers.None);
        window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(at, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static TextBox Editor(DiagramView view) => view.FindControl<TextBox>("InlineEditor")!;

    [Fact]
    public void DoubleClickTypeEnter_ChangesTheText_AsOneStep()
        => fixture.Run(() =>
        {
            (Window window, DiagramView view, DiagramSession session) = Show();

            DoubleClick(window, new Point(100, 70));
            Assert.True(Editor(view).IsVisible);
            Assert.Equal("Old", Editor(view).Text);

            window.KeyTextInput("New");
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("New", ((GeometricShape)session.Editor.Document.Shapes[0]).Text);
            Assert.False(Editor(view).IsVisible);
            session.Editor.Undo();
            Assert.Equal("Old", ((GeometricShape)session.Editor.Document.Shapes[0]).Text);

            window.Close();
        });

    [Fact]
    public void Escape_LeavesTheTextUnchanged()
        => fixture.Run(() =>
        {
            (Window window, DiagramView view, DiagramSession session) = Show();

            DoubleClick(window, new Point(100, 70));
            window.KeyTextInput("New");
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("Old", ((GeometricShape)session.Editor.Document.Shapes[0]).Text);
            Assert.False(Editor(view).IsVisible);
            Assert.False(session.Editor.CanUndo);

            window.Close();
        });

    [Fact]
    public void F2_EditsTheSelectedShape()
        => fixture.Run(() =>
        {
            (Window window, DiagramView view, DiagramSession session) = Show();

            window.MouseDown(new Point(100, 70), MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(new Point(100, 70), MouseButton.Left, RawInputModifiers.None);
            window.KeyPress(Key.F2, RawInputModifiers.None, PhysicalKey.F2, null);
            Dispatcher.UIThread.RunJobs();

            Assert.True(Editor(view).IsVisible);
            Assert.NotNull(view.Editing);

            window.Close();
        });

    [Fact]
    public void TheEditor_SetsTheTextInTheShapesSizeAndFamily_ThenBackInTheDefaultFont()
        => fixture.Run(() =>
        {
            (Window window, DiagramView view, DiagramSession session) = Show();
            global::Avalonia.Media.FontFamily themeFont = Editor(view).FontFamily;
            session.Editor.UpdateShape("a", shape => ((GeometricShape)shape) with { FontSize = 20, FontFamily = "DejaVu Serif" });

            DoubleClick(window, new Point(100, 70));

            Assert.Equal(20, Editor(view).FontSize);
            Assert.Equal("DejaVu Serif", Editor(view).FontFamily.Name);

            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            session.Editor.UpdateShape("a", shape => ((GeometricShape)shape) with { FontSize = 13, FontFamily = null });
            DoubleClick(window, new Point(100, 70));

            Assert.Equal(13, Editor(view).FontSize);
            Assert.Equal(themeFont, Editor(view).FontFamily);

            window.Close();
        });
}
