using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class InspectorViewTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void EnterInAField_CommitsIt()
        => fixture.Run(() =>
        {
            DiagramSession session = new(
                new DiagramEditor(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a", X = 10, Y = 10 }] }),
                new AvaloniaTextMeasurer());
            ActiveSession active = new() { Current = session };
            InspectorView inspector = new() { DataContext = new InspectorViewModel(active, new ArrangeCommandsViewModel(active), new FakeIconPicker()) };
            DiagramCanvas canvas = new() { Session = session };
            DockPanel root = new();
            DockPanel.SetDock(inspector, Dock.Right);
            root.Children.Add(inspector);
            root.Children.Add(canvas);
            Window window = new() { Content = root, Width = 800, Height = 600 };
            window.Show();
            session.Editor.Select(["a"]);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            DoubleEditor width = inspector.FindControl<DoubleEditor>("WidthField")!;
            width.Focus();
            width.SelectAll();
            window.KeyTextInput("250");
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(250, session.Editor.Document.Shapes[0].Width);
            Assert.True(canvas.IsFocused);

            window.Close();
        });
}
