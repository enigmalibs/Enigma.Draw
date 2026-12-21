using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// The shell: a menu bar and the three hosts the Enigma services draw into.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class MainWindowTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheWindow_HoldsAMenuAndTheThreeHosts()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();
            window.Show();

            Assert.Single(window.GetLogicalDescendants().OfType<Menu>());
            Assert.IsType<ContentDialog>(window.HostDialog);
            Assert.IsType<Overlay>(window.HostOverlay);
            Assert.IsType<InfoBar>(window.HostInfoBar);

            window.Close();
        });
    }

    [Fact]
    public void TheWindow_CarriesTheApplicationIcon()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();

            Assert.NotNull(window.Icon);
        });
    }

    [Fact]
    public void DraggingThePanelBorders_ResizesThePanels_WithinTheirRanges_AndSavesOnRelease()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            MainWindowViewModel viewModel = host.Services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = viewModel;
            window.Show();
            Dispatcher.UIThread.RunJobs();

            PanelResizer palette = window.FindControl<PanelResizer>("PaletteResizer")!;
            PanelResizer inspector = window.FindControl<PanelResizer>("InspectorResizer")!;
            Assert.Equal(AppSettings.DefaultPaletteWidth, window.FindControl<PaletteView>("Palette")!.Bounds.Width);

            palette.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(40, 0) });
            inspector.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(-30, 0) });
            window.UpdateLayout();

            Assert.Equal(248, viewModel.View.PaletteWidth);
            Assert.Equal(290, viewModel.View.InspectorWidth);
            Assert.Equal(248, window.FindControl<PaletteView>("Palette")!.Bounds.Width);
            Assert.Equal(290, window.FindControl<InspectorView>("Inspector")!.Bounds.Width);

            palette.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(-1000, 0) });
            Assert.Equal(AppSettings.MinPaletteWidth, viewModel.View.PaletteWidth);

            string path = folder.PathOf(AppPaths.SettingsFileName);
            palette.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent, Vector = default });
            await UiWait.UntilAsync(
                () => File.Exists(path) && File.ReadAllText(path).Contains("\"PaletteWidth\": 160", System.StringComparison.Ordinal),
                "the settings file holds the palette width");

            Assert.Contains("\"InspectorWidth\": 290", File.ReadAllText(path), System.StringComparison.Ordinal);

            window.Close();
        });
    }

    [Fact]
    public void APointerDrag_OnThePaletteBorder_WidensIt()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            MainWindowViewModel viewModel = host.Services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = viewModel;
            window.Show();
            Dispatcher.UIThread.RunJobs();

            PanelResizer palette = window.FindControl<PanelResizer>("PaletteResizer")!;
            Point grab = palette.TranslatePoint(new Point(3, 200), window)!.Value;

            window.MouseDown(grab, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(grab + new Point(30, 0), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            window.MouseMove(grab + new Point(50, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(grab + new Point(50, 0), MouseButton.Left, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(AppSettings.DefaultPaletteWidth + 50, viewModel.View.PaletteWidth);

            window.Close();
        });
    }

    [Fact]
    public void AHiddenPanel_HidesItsBorder()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            MainWindowViewModel viewModel = host.Services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = viewModel;
            window.Show();

            viewModel.View.ToggleInspectorCommand.Execute(null);
            Dispatcher.UIThread.RunJobs();

            Assert.True(window.FindControl<PanelResizer>("PaletteResizer")!.IsEffectivelyVisible);
            Assert.False(window.FindControl<PanelResizer>("InspectorResizer")!.IsEffectivelyVisible);

            window.Close();
        });
    }
}
