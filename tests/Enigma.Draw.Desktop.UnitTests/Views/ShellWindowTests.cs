using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// What the window makes of the library's shell: its title bar, and the places it gives the menu, the content and the
/// hosts.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellWindowTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheTitleBar_ShowsTheIconThenTheTitle_WhichFollowsTheDocument()
        => Run(fixture, async (window, model) =>
        {
            Control bar = Part<Control>(window, "PART_TitleBar");
            TextBlock title = Part<TextBlock>(window, "PART_Title");
            Image icon = window.FindControl<Image>("TitleIcon")!;

            Assert.Equal(new Size(20, 20), icon.Bounds.Size);
            Assert.Equal(new PixelSize(40, 40), Assert.IsType<Bitmap>(icon.Source).PixelSize);
            Assert.True(bar.IsVisualAncestorOf(icon), "The icon is in the title bar.");
            Assert.True(Left(icon, window) < Left(title, window), "The icon comes before the title.");
            Assert.True(Left(title, window) < 100, "The title is on the left.");
            Assert.Equal("Enigma Draw", title.Text);

            model.Workspace.NewCommand.Execute(null);
            model.Workspace.ActiveTab!.Session.Editor.AddShape(new GeometricShape { Id = "a" });
            await UiWait.UntilAsync(() => title.Text != "Enigma Draw", "the title names the document");

            Assert.Equal(model.Title, title.Text);
            Assert.Equal(window.Title, title.Text);
            model.Workspace.ActiveTab.Session.Editor.MarkSaved();
        });

    [Fact]
    public void TheMenu_IsBelowTheTitleBar_AndAboveTheContent()
        => Run(fixture, (window, _) =>
        {
            Control bar = Part<Control>(window, "PART_TitleBar");
            Menu menu = window.FindControl<Menu>("MainMenu")!;
            Control content = window.FindControl<Control>("DiagramsPage")!;

            Assert.Same(menu, window.MenuBar);
            Assert.Equal(ShellMenuBarPlacement.BelowTitleBar, window.MenuBarPlacement);
            Assert.True(Top(menu, window) >= Top(bar, window) + bar.Bounds.Height, "The menu is under the title bar.");
            Assert.True(Top(content, window) >= Top(menu, window) + menu.Bounds.Height, "The content is under the menu.");

            return Task.CompletedTask;
        });

    [Fact]
    public void AltAndTheLetterOfAMenu_OpenIt()
        => Run(fixture, async (window, _) =>
        {
            MenuItem file = window.FindControl<Menu>("MainMenu")!.Items.OfType<MenuItem>().First();

            window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
            window.KeyPress(Key.F, RawInputModifiers.Alt, PhysicalKey.F, "f");
            await UiWait.UntilAsync(() => file.IsSubMenuOpen, "Alt+F opened the File menu");

            file.Close();
        });

    [Fact]
    public void TheShellsRightPanel_IsNotUsed_AndTheTitleBarHasNoButtonForIt()
        => Run(fixture, (window, _) =>
        {
            // The application's own panel, in the content.
            Assert.True(window.FindControl<InspectorView>("Inspector")!.IsEffectivelyVisible);

            Assert.Null(window.RightPanel);
            Assert.False(window.IsRightPanelOpen);
            Assert.False(Part<Button>(window, "PART_RightPanelToggleButton").IsVisible);
            Assert.False(Part<Control>(window, "PART_RightPanel").IsVisible);

            return Task.CompletedTask;
        });

    [Fact]
    public void TheDialogHost_KeepsItsSizes_AndTabInsideTheDialog()
        => Run(fixture, (window, _) =>
        {
            Assert.Equal(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(window.DialogHost));
            Assert.Equal(360, window.DialogHost.DialogMinWidth);
            Assert.Equal(860, window.DialogHost.DialogMaxWidth);
            Assert.Equal(640, window.DialogHost.DialogMaxHeight);

            return Task.CompletedTask;
        });

    [Fact]
    public void TheCorners_HaveASmallRadius()
        => Run(fixture, (window, _) =>
        {
            Assert.Equal(new CornerRadius(6), window.CornerRadius);

            return Task.CompletedTask;
        });

    internal static TPart Part<TPart>(MainWindow window, string name)
        where TPart : Control
        => window.GetVisualDescendants().OfType<TPart>().Single(part => part.Name == name && ReferenceEquals(part.TemplatedParent, window));

    internal static double Left(Visual visual, MainWindow window) => visual.TranslatePoint(default, window)!.Value.X;

    internal static double Top(Visual visual, MainWindow window) => visual.TranslatePoint(default, window)!.Value.Y;

    // A new document with one shape, selected and counted as saved, so that the window closes without a question.
    internal static DocumentTabViewModel AddShape(MainWindowViewModel model, Shape shape)
    {
        model.Workspace.NewCommand.Execute(null);
        DocumentTabViewModel tab = model.Workspace.ActiveTab!;
        tab.Session.Editor.AddShape(shape);
        tab.Session.Editor.Select([shape.Id]);
        tab.Session.Editor.MarkSaved();

        return tab;
    }

    // The application's window, shown and wired as the application does, with settings of its own.
    internal static void Run(HeadlessAvaloniaFixture fixture, Func<MainWindow, MainWindowViewModel, Task> test)
    {
        using TempFolder folder = new();
        Run(fixture, folder, test);
    }

    // The same, with the settings in a folder the test can look at, or has put a file in.
    internal static void Run(HeadlessAvaloniaFixture fixture, TempFolder folder, Func<MainWindow, MainWindowViewModel, Task> test)
        => fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            MainWindowViewModel model = host.Services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = model;
            App.RegisterHosts(host.Services, window);
            window.Show();
            await UiWait.SettleAsync();

            await test(window, model);

            window.Close();
        });
}
