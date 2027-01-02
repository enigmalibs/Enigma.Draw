using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// The diagram behind the settings page, in the real window: no menu and no shortcut acts on it, and what is about a tab
/// brings it back.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class HiddenDiagramTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void EveryKeyOfTheWindow_LeavesTheHiddenDiagramAsItIs()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            DocumentTabViewModel tab = ShellWindowTests.AddShape(model, new GeometricShape { Id = "a", X = 50, Y = 50 });
            tab.Session.Editor.Apply(document => document with { Shapes = document.Shapes.Add(new GeometricShape { Id = "b" }) });
            tab.Session.Editor.MarkSaved();
            await SettingsPageTests.ShowSettingsAsync(window, model);
            DiagramDocument document = tab.Session.Editor.Document;
            (double Zoom, object Pan) view = (tab.Session.Viewport.Zoom, tab.Session.Viewport.Pan);

            // All but what is about a tab or opens something, tested below.
            ICommand[] others =
            [
                model.Workspace.NewCommand, model.Workspace.OpenCommand, model.Workspace.SaveCommand, model.Workspace.SaveAsCommand,
                model.Workspace.CloseTabCommand, model.Workspace.NextTabCommand, model.Workspace.PreviousTabCommand,
                model.ShortcutsCommand, model.Shell.ShowSettingsCommand,
            ];
            KeyBinding[] bindings = [.. window.KeyBindings.Where(binding => !others.Contains(binding.Command))];
            Assert.Equal(window.KeyBindings.Count - others.Length, bindings.Length);

            Assert.All(bindings, binding =>
            {
                Assert.False(binding.Command.CanExecute(binding.CommandParameter), $"{binding.Gesture} is off.");
                window.KeyPress(binding.Gesture.Key, (RawInputModifiers)binding.Gesture.KeyModifiers, PhysicalKey.None, null);
            });
            SettingsPageTests.Press(window, Key.Delete, PhysicalKey.Delete, RawInputModifiers.None);
            await UiWait.SettleAsync();

            Assert.Same(document, tab.Session.Editor.Document);
            Assert.Equal(view, (tab.Session.Viewport.Zoom, tab.Session.Viewport.Pan));
            Assert.True(model.Shell.IsSettingsPage);
        });

    [Fact]
    public void TheDiagramsMenuItems_AreOff_AndOnAgainWithTheDiagram()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            ShellWindowTests.AddShape(model, new GeometricShape { Id = "a", Width = 120, Height = 60 });
            ICommand[] commands =
            [
                model.Edit.DeleteCommand, model.Edit.PasteCommand, model.Edit.SelectAllCommand, model.Arrange.BringToFrontCommand,
                model.Arrange.TogglePinCommand, model.View.ZoomInCommand, model.View.ZoomToFitCommand,
                model.Export.ExportDiagramPngCommand, model.Export.ExportSelectionSvgCommand, model.Export.CopyAsSvgCommand,
            ];
            Button zoom = window.FindControl<Button>("ZoomStatus")!;
            TextBlock selection = window.FindControl<TextBlock>("SelectionStatus")!;
            Assert.All(commands, command => Assert.True(command.CanExecute(null)));

            await SettingsPageTests.ShowSettingsAsync(window, model);
            Assert.All(commands, command => Assert.False(command.CanExecute(null)));
            Assert.False(zoom.IsVisible);
            Assert.True(string.IsNullOrEmpty(selection.Text));

            model.Shell.ShowDiagrams();
            await UiWait.SettleAsync();
            Assert.All(commands, command => Assert.True(command.CanExecute(null)));
            Assert.True(zoom.IsVisible);
            Assert.Equal("120 × 60 at 0°", selection.Text);
            Assert.Equal(120, model.Inspector.Width);
        });

    [Theory]
    [InlineData(Key.N, PhysicalKey.N, RawInputModifiers.Control)]
    [InlineData(Key.Tab, PhysicalKey.Tab, RawInputModifiers.Control)]
    [InlineData(Key.Tab, PhysicalKey.Tab, RawInputModifiers.Control | RawInputModifiers.Shift)]
    [InlineData(Key.W, PhysicalKey.W, RawInputModifiers.Control)]
    public void AKeyAboutATab_BringsTheDiagramsBack_WithTheKeyboard(Key key, PhysicalKey physical, RawInputModifiers modifiers)
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            ShellWindowTests.AddShape(model, new GeometricShape { Id = "a" });
            ShellWindowTests.AddShape(model, new GeometricShape { Id = "b" });
            await SettingsPageTests.ShowSettingsAsync(window, model);

            SettingsPageTests.Press(window, key, physical, modifiers);

            await UiWait.UntilAsync(
                () => model.Shell.IsDiagramsPage && SettingsPageTests.Canvas(window).IsKeyboardFocusWithin,
                "the diagrams are back and the canvas has the keyboard");
        });

    [Fact]
    public void AFileAlreadyOpen_BringsTheDiagramsBack()
    {
        using TempFolder folder = new();

        ShellWindowTests.Run(fixture, folder, async (window, model) =>
        {
            string path = folder.PathOf("a.edraw");
            await new DiagramFileStore().SaveAsync(path, DiagramDocument.Empty);
            await model.Workspace.OpenFilesAsync([path]);
            await SettingsPageTests.ShowSettingsAsync(window, model);

            await model.Workspace.OpenFilesAsync([path]);

            Assert.True(model.Shell.IsDiagramsPage);
            Assert.Single(model.Workspace.Tabs);
        });
    }

    [Fact]
    public void CtrlS_SavesFromTheSettings_AndStaysThere()
    {
        using TempFolder folder = new();

        ShellWindowTests.Run(fixture, folder, async (window, model) =>
        {
            DocumentTabViewModel tab = ShellWindowTests.AddShape(model, new GeometricShape { Id = "a" });
            tab.FilePath = folder.PathOf("a.edraw");
            tab.Session.Editor.Apply(document => document with { Shapes = document.Shapes.Add(new GeometricShape { Id = "b" }) });
            await SettingsPageTests.ShowSettingsAsync(window, model);

            SettingsPageTests.Press(window, Key.S, PhysicalKey.S, RawInputModifiers.Control);
            await UiWait.UntilAsync(() => File.Exists(tab.FilePath) && !tab.IsDirty, "the diagram is saved");

            Assert.Equal(2, (await new DiagramFileStore().LoadAsync(tab.FilePath)).Shapes.Count);
            Assert.True(model.Shell.IsSettingsPage);
        });
    }

    [Fact]
    public void ClosingTheWindowFromTheSettings_AsksOverTheDiagram_AndCancelGivesItTheKeyboard()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            DocumentTabViewModel tab = ShellWindowTests.AddShape(model, new GeometricShape { Id = "a" });
            tab.Session.Editor.Apply(document => document with { Shapes = document.Shapes.Add(new GeometricShape { Id = "b" }) });
            await SettingsPageTests.ShowSettingsAsync(window, model);

            window.Close();
            await UiWait.UntilAsync(() => window.DialogHost.IsOpen, "the window asks about the changes");
            Assert.True(model.Shell.IsDiagramsPage);
            await UiWait.SettleAsync();
            Assert.True(window.DialogHost.IsKeyboardFocusWithin, "The dialog keeps the keyboard.");

            SettingsPageTests.Press(window, Key.Escape, PhysicalKey.Escape, RawInputModifiers.None);
            await UiWait.UntilAsync(
                () => !window.DialogHost.IsOpen && SettingsPageTests.Canvas(window).IsKeyboardFocusWithin,
                "the canvas has the keyboard");

            Assert.True(tab.IsDirty);
            tab.Session.Editor.MarkSaved();
        });
}
