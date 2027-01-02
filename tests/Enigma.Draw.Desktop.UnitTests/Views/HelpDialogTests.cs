using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Enigma.Draw.Core;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class HelpDialogTests(HeadlessAvaloniaFixture fixture)
{
    private static MainWindow Show(IHost host)
    {
        MainWindow window = host.Services.GetRequiredService<MainWindow>();
        window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();
        App.RegisterHosts(host.Services, window);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        return window;
    }

    [Fact]
    public void F1_OpensTheReference_WithItsFiveGroups_AndEscClosesIt()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = Show(host);

            window.KeyPress(Key.F1, RawInputModifiers.None, PhysicalKey.F1, null);
            window.KeyRelease(Key.F1, RawInputModifiers.None, PhysicalKey.F1, null);
            Dispatcher.UIThread.RunJobs();

            Assert.True(window.DialogHost.IsOpen);
            Assert.Equal("Keyboard & mouse", window.DialogHost.Title);
            ShortcutsView view = Assert.IsType<ShortcutsView>(window.DialogHost.Content);
            window.UpdateLayout();
            string[] headings = [.. view.GetLogicalDescendants().OfType<TextBlock>().Where(text => text.Classes.Contains("group")).Select(text => text.Text!)];
            Assert.Equal(["File", "Edit", "View", "Arrange", "Canvas"], headings);

            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            window.KeyRelease(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();

            Assert.False(window.DialogHost.IsOpen);

            window.Close();
        });
    }

    [Fact]
    public void About_ShowsTheNameVersionAndCopyright()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = Show(host);

            ((MainWindowViewModel)window.DataContext!).AboutCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            Assert.True(window.DialogHost.IsOpen);
            Assert.Equal("About Enigma Draw", window.DialogHost.Title);
            AboutView view = Assert.IsType<AboutView>(window.DialogHost.Content);
            Assert.Equal("Enigma Draw", view.FindControl<TextBlock>("ProductName")!.Text);
            Assert.StartsWith($"Version {AppInfo.Version}", view.FindControl<SelectableTextBlock>("VersionLine")!.Text, System.StringComparison.Ordinal);

            // The application's own picture, not a glyph: its largest frame, drawn at 96 px.
            Image icon = view.FindControl<Image>("AppIcon")!;
            Bitmap picture = Assert.IsType<Bitmap>(icon.Source);
            Assert.Equal(new PixelSize(256, 256), picture.PixelSize);
            Assert.Equal(96, icon.Width);

            window.Close();
        });
    }
}
