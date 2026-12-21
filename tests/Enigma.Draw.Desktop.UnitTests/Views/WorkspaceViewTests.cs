using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class WorkspaceViewTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ATabsTitle_ShowsInTheStrip()
        => fixture.Run(() =>
        {
            using WorkspaceHarness harness = new();
            harness.Workspace.NewCommand.Execute(null);
            WorkspaceView view = new() { DataContext = harness.Workspace };
            Window window = new() { Content = view, Width = 800, Height = 600 };
            window.Show();
            window.UpdateLayout();

            Assert.Contains(
                view.GetVisualDescendants().OfType<TextBlock>(),
                block => block.Classes.Contains("tabTitle") && block.Text == "Untitled-1");

            window.Close();
        });

    [Fact]
    public void WithoutATab_TheHintShows()
        => fixture.Run(() =>
        {
            using WorkspaceHarness harness = new();
            WorkspaceView view = new() { DataContext = harness.Workspace };
            Window window = new() { Content = view, Width = 800, Height = 600 };
            window.Show();
            window.UpdateLayout();

            Assert.Contains(
                view.GetVisualDescendants().OfType<TextBlock>(),
                block => block.IsEffectivelyVisible && block.Text == "No diagram is open. Use File → New or File → Open…");

            window.Close();
        });
}
