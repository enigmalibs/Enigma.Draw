using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Controls;

[Collection(HeadlessCollection.Name)]
public sealed class DiagramCanvasInputTests(HeadlessAvaloniaFixture fixture)
{
    private static (Window Window, DiagramSession Session) Show()
    {
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a", X = 50, Y = 50 }] }),
            new AvaloniaTextMeasurer());
        Window window = new() { Content = new DiagramCanvas { Session = session }, Width = 400, Height = 300 };
        window.Show();
        window.UpdateLayout();

        return (window, session);
    }

    [Fact]
    public void PressMoveRelease_OnAShape_MovesIt()
        => fixture.Run(() =>
        {
            (Window window, DiagramSession session) = Show();

            window.MouseDown(new Point(60, 60), MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(new Point(80, 70), RawInputModifiers.LeftMouseButton);
            window.MouseMove(new Point(100, 90), RawInputModifiers.LeftMouseButton);
            window.MouseUp(new Point(100, 90), MouseButton.Left, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Shape moved = session.Editor.Document.Shapes[0];
            Assert.Equal(90, moved.X);
            Assert.Equal(80, moved.Y);
            Assert.True(session.Editor.CanUndo);

            window.Close();
        });

    [Fact]
    public void Delete_RemovesTheSelection()
        => fixture.Run(() =>
        {
            (Window window, DiagramSession session) = Show();

            window.MouseDown(new Point(60, 60), MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(new Point(60, 60), MouseButton.Left, RawInputModifiers.None);
            window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            window.KeyRelease(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(session.Editor.Document.Shapes);

            window.Close();
        });

    [Fact]
    public void ArrowKeys_NudgeTheSelection()
        => fixture.Run(() =>
        {
            (Window window, DiagramSession session) = Show();

            window.MouseDown(new Point(60, 60), MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(new Point(60, 60), MouseButton.Left, RawInputModifiers.None);
            window.KeyPress(Key.Right, RawInputModifiers.Shift, PhysicalKey.ArrowRight, null);
            window.KeyRelease(Key.Right, RawInputModifiers.Shift, PhysicalKey.ArrowRight, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(60, session.Editor.Document.Shapes[0].X);

            window.Close();
        });
}
