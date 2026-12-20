using System.Linq;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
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
}
