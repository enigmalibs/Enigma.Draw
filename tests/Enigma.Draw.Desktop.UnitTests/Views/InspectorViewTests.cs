using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;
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

    [Fact]
    public void AClassifier_ShowsItsMembers_AndAddsOne()
        => fixture.Run(() =>
        {
            DiagramSession session = new(
                new DiagramEditor(DiagramDocument.Empty with
                {
                    Shapes = [new UmlClassifierShape { Id = "c", Attributes = [UmlMemberText.Parse("- id: int"), UmlMemberText.Parse("+ name: string")] }],
                }),
                new AvaloniaTextMeasurer());
            ActiveSession active = new() { Current = session };
            InspectorView inspector = new() { DataContext = new InspectorViewModel(active, new ArrangeCommandsViewModel(active), new FakeIconPicker()) };
            Window window = new() { Content = inspector, Width = 300, Height = 900 };
            window.Show();
            session.Editor.Select(["c"]);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(inspector.FindControl<StackPanel>("UmlSection")!.IsVisible);
            Assert.Equal(2, inspector.FindControl<ItemsControl>("UmlAttributes")!.GetVisualDescendants().OfType<TextBox>().Count(box => AutomationProperties.GetName(box) == "Signature"));

            inspector.FindControl<Button>("AddAttributeButton")!.Command!.Execute(null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(3, ((UmlClassifierShape)session.Editor.Document.Shapes[0]).Attributes.Count);
            Assert.Equal(3, inspector.FindControl<ItemsControl>("UmlAttributes")!.GetVisualDescendants().OfType<TextBox>().Count(box => AutomationProperties.GetName(box) == "Signature"));

            window.Close();
        });

    [Fact]
    public void TwoShapes_ShowTheGeometry_WithMixedForWhatDiffers()
        => fixture.Run(() =>
        {
            DiagramSession session = new(
                new DiagramEditor(DiagramDocument.Empty with
                {
                    Shapes = [new GeometricShape { Id = "a", X = 10, Y = 10 }, new GeometricShape { Id = "b", X = 200, Y = 10 }],
                }),
                new AvaloniaTextMeasurer());
            ActiveSession active = new() { Current = session };
            InspectorView inspector = new() { DataContext = new InspectorViewModel(active, new ArrangeCommandsViewModel(active), new FakeIconPicker()) };
            Window window = new() { Content = inspector, Width = 300, Height = 900 };
            window.Show();
            session.Editor.Select(["a", "b"]);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.True(inspector.FindControl<StackPanel>("GeometrySection")!.IsEffectivelyVisible);
            DoubleEditor x = inspector.FindControl<DoubleEditor>("XField")!;
            Assert.True(string.IsNullOrEmpty(x.Text));
            Assert.Equal("Mixed", x.PlaceholderText);
            Assert.Equal(10, inspector.FindControl<DoubleEditor>("YField")!.Value);

            // Leaving the empty field commits nothing.
            x.Focus();
            inspector.FindControl<DoubleEditor>("YField")!.Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.Equal([10d, 200d], session.Editor.Document.Shapes.Select(shape => shape.X));
            Assert.False(session.Editor.CanUndo);

            window.Close();
        });
}

