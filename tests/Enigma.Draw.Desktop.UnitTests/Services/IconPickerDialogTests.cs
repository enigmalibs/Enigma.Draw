using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

/// <summary>
/// The icon picker in the real window: sized to the window, the icon list filling it, and the
/// dialog's own sizes back afterwards.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class IconPickerDialogTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ThePicker_TakesThreeQuartersOfTheWindow_FollowsIt_AndPutsTheDialogSizesBack()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();
            App.RegisterHosts(host.Services, window);
            window.Width = 1200;
            window.Height = 800;
            window.Show();
            Dispatcher.UIThread.RunJobs();

            ContentDialog dialog = window.FindControl<ContentDialog>("HostDialog")!;
            Task<IconChoice?> pick = host.Services.GetRequiredService<IIconPicker>().PickAsync(null);
            Border? card = null;
            await UiWait.UntilAsync(
                () => (card = dialog.GetVisualDescendants().OfType<Border>().FirstOrDefault(border => border.Name == "PART_Card")) is { Bounds.Width: > 0 },
                "the dialog's card is laid out");

            Assert.InRange(card!.Bounds.Width, 0.70 * 1200, 0.80 * 1200);
            Assert.InRange(card.Bounds.Height, 0.70 * 800, 0.80 * 800);

            ListBox list = dialog.GetVisualDescendants().OfType<IconPickerView>().Single().FindControl<ListBox>("IconList")!;
            Assert.True(list.Bounds.Height > 0.6 * card.Bounds.Height, $"The list is {list.Bounds.Height} of {card.Bounds.Height}.");
            Assert.True(list.Bounds.Width > 0.85 * card.Bounds.Width, $"The list is {list.Bounds.Width} of {card.Bounds.Width}.");

            window.Width = 1000;
            await UiWait.UntilAsync(() => card.Bounds.Width == 750, "the card follows the window");

            await host.Services.GetRequiredService<IContentDialogService>().HideAsync();
            Assert.Null(await pick);

            Assert.Equal(
                (double.NaN, double.NaN, 360d, 860d, 0d, 640d),
                (dialog.DialogWidth, dialog.DialogHeight, dialog.DialogMinWidth, dialog.DialogMaxWidth, dialog.DialogMinHeight, dialog.DialogMaxHeight));

            window.Close();
        });
    }

    // The dialog focuses its first button that can be pressed, which is Cancel while no icon is chosen:
    // without a focus of its own, the picker would close on Enter.
    [Fact]
    public void ThePicker_OpensWithTheFocusInTheSearchBox()
    {
        using TempFolder folder = new();

        fixture.RunAsync(async () =>
        {
            using IHost host = CompositionRootTests.BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();
            App.RegisterHosts(host.Services, window);
            window.Show();
            Dispatcher.UIThread.RunJobs();

            Task<IconChoice?> pick = host.Services.GetRequiredService<IIconPicker>().PickAsync(null);
            await UiWait.UntilAsync(() => window.HostDialog.IsOpen, "the picker is open");
            await UiWait.SettleAsync();

            Assert.Equal("SearchBox", (window.FocusManager!.GetFocusedElement() as Control)?.Name);

            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            await UiWait.SettleAsync();
            Assert.True(window.HostDialog.IsOpen);

            await host.Services.GetRequiredService<IContentDialogService>().HideAsync();
            Assert.Null(await pick);
            window.Close();
        });
    }
}
