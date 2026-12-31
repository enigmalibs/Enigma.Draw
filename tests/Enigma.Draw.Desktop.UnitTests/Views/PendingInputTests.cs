using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// Text typed and not yet committed, in the real window: it is part of what a command saves, closes or leaves.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class PendingInputTests(HeadlessAvaloniaFixture fixture)
{
    private static (MainWindow Window, MainWindowViewModel Model, DocumentTabViewModel Tab) Show(IHost host, string path)
    {
        MainWindow window = host.Services.GetRequiredService<MainWindow>();
        MainWindowViewModel model = host.Services.GetRequiredService<MainWindowViewModel>();
        window.DataContext = model;
        App.RegisterHosts(host.Services, window);
        model.Workspace.NewCommand.Execute(null);

        DocumentTabViewModel tab = model.Workspace.ActiveTab!;
        tab.Session.Editor.AddShape(new GeometricShape { Id = "a", X = 50, Y = 50, Text = "Old" });
        tab.Session.Editor.Select(["a"]);
        tab.Session.Editor.MarkSaved();
        tab.FilePath = path;

        window.Show();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        return (window, model, tab);
    }

    private static void TypeInPlace(MainWindow window, DocumentTabViewModel tab)
    {
        tab.Session.Interaction.RequestTextEdit();
        Dispatcher.UIThread.RunJobs();
        window.KeyTextInput("New");
    }

    private static TextBox TypeInTheInspector(MainWindow window)
    {
        window.UpdateLayout();
        TextBox box = window.Inspector.FindControl<TextBox>("TextField")!;
        box.Focus();
        box.SelectAll();
        window.KeyTextInput("New");

        return box;
    }

    private static void Press(MainWindow window, Key key, PhysicalKey physical, RawInputModifiers modifiers)
    {
        window.KeyPress(key, modifiers, physical, null);
        window.KeyRelease(key, modifiers, physical, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static string TextOf(DiagramDocument document) => ((GeometricShape)document.Shapes[0]).Text;

    [Fact]
    public void CtrlS_SavesTheTextBeingTypedOnTheCanvas()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            string path = folder.PathOf("a.edraw");
            (MainWindow window, _, DocumentTabViewModel tab) = Show(host, path);

            TypeInPlace(window, tab);
            Press(window, Key.S, PhysicalKey.S, RawInputModifiers.Control);
            await UiWait.UntilAsync(() => File.Exists(path) && !tab.IsDirty, "the diagram is saved");

            Assert.Equal("New", TextOf(await new DiagramFileStore().LoadAsync(path)));

            window.Close();
        });
    }

    [Fact]
    public void CtrlS_SavesTheTextBeingTypedInTheInspector_AndLeavesTheCaretThere()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            string path = folder.PathOf("a.edraw");
            (MainWindow window, _, DocumentTabViewModel tab) = Show(host, path);

            TextBox box = TypeInTheInspector(window);
            Press(window, Key.S, PhysicalKey.S, RawInputModifiers.Control);
            await UiWait.UntilAsync(() => File.Exists(path) && !tab.IsDirty, "the diagram is saved");

            Assert.Equal("New", TextOf(await new DiagramFileStore().LoadAsync(path)));

            // Typing goes on in the field: on the canvas, the next Backspace would delete the shape.
            window.KeyTextInput("er");
            Assert.Equal("Newer", box.Text);

            tab.Session.Editor.MarkSaved();
            box.Text = "New";
            window.Close();
        });
    }

    [Fact]
    public void CtrlS_SavesTheNumberBeingTypedInTheInspector()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            string path = folder.PathOf("a.edraw");
            (MainWindow window, _, DocumentTabViewModel tab) = Show(host, path);

            DoubleEditor field = window.Inspector.FindControl<DoubleEditor>("XField")!;
            field.Focus();
            Dispatcher.UIThread.RunJobs();
            field.SelectAll();
            window.KeyTextInput("77");
            Press(window, Key.S, PhysicalKey.S, RawInputModifiers.Control);
            await UiWait.UntilAsync(() => File.Exists(path) && !tab.IsDirty, "the diagram is saved");

            Assert.Equal(77, (await new DiagramFileStore().LoadAsync(path)).Shapes[0].X);

            window.Close();
        });
    }

    [Fact]
    public void ClosingTheWindow_AsksAboutTheTextBeingTyped()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            (MainWindow window, _, DocumentTabViewModel tab) = Show(host, folder.PathOf("a.edraw"));
            bool closed = false;
            window.Closed += (_, _) => closed = true;

            TypeInPlace(window, tab);
            window.Close();
            await UiWait.UntilAsync(() => window.HostDialog.IsOpen || closed, "the window asked or closed");

            Assert.False(closed);
            Assert.True(tab.IsDirty);
            Assert.Equal("New", TextOf(tab.Session.Editor.Document));

            window.HostDialog.IsOpen = false;
            await UiWait.SettleAsync();
            tab.Session.Editor.MarkSaved();
            window.Close();
        });
    }

    [Fact]
    public void ShowingAnotherTab_KeepsTheTextBeingTypedInTheInspector()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            (MainWindow window, MainWindowViewModel model, DocumentTabViewModel tab) = Show(host, folder.PathOf("a.edraw"));

            TypeInTheInspector(window);
            model.Workspace.NewCommand.Execute(null);
            await UiWait.SettleAsync();

            Assert.Equal("New", TextOf(tab.Session.Editor.Document));

            tab.Session.Editor.MarkSaved();
            window.Close();
        });
    }
}
