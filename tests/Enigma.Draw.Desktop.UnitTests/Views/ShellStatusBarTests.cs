using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// The status bar in the shell's place: where it is, how high its items are, and what gives way when it is short of
/// room.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellStatusBarTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheBar_IsTheShells_AlongTheWholeBottomOfTheWindow()
        => ShellWindowTests.Run(fixture, async (window, _) =>
        {
            ShellStatusBar bar = window.FindControl<ShellStatusBar>("MainStatusBar")!;
            await UiWait.SettleAsync();

            Assert.Same(bar, window.StatusBar);
            Assert.Equal(0, ShellWindowTests.Left(bar, window));
            Assert.Equal(window.Bounds.Width, bar.Bounds.Width);
            Assert.Equal(26, bar.Bounds.Height);
            Assert.Equal(window.Bounds.Height, ShellWindowTests.Top(bar, window) + bar.Bounds.Height);
        });

    [Fact]
    public void TheZoom_IsBeforeTheSelection_AndItsMenuOpensFromTheWholeHeightOfTheBar()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            ShellWindowTests.AddShape(model, new GeometricShape { Id = "a", Width = 120, Height = 60 });
            await UiWait.SettleAsync();
            Button zoom = window.FindControl<Button>("ZoomStatus")!;
            TextBlock selection = window.FindControl<TextBlock>("SelectionStatus")!;

            Assert.Equal("100 %", zoom.Content);
            Assert.Equal("120 × 60 at 0°", selection.Text);
            Assert.True(ShellWindowTests.Left(zoom, window) + zoom.Bounds.Width <= ShellWindowTests.Left(selection, window));
            Assert.Equal(25, zoom.Bounds.Height);
            Assert.Equal(window.Bounds.Height, ShellWindowTests.Top(zoom, window) + zoom.Bounds.Height);

            // On the last line of the bar.
            Point edge = new(ShellWindowTests.Left(zoom, window) + 5, window.Bounds.Height - 1);
            window.MouseDown(edge, MouseButton.Left);
            window.MouseUp(edge, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(zoom.Flyout!.IsOpen);
            zoom.Flyout.Hide();
        });

    [Fact]
    public void ALongMessage_EndsWithAnEllipsis_AndNeverCoversTheItemsOnTheRight()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            window.Width = 760;
            ShellWindowTests.AddShape(model, new GeometricShape { Id = "a" });
            await UiWait.SettleAsync();
            TextBlock message = window.FindControl<TextBlock>("MessageLine")!;
            Button zoom = window.FindControl<Button>("ZoomStatus")!;
            double zoomLeft = ShellWindowTests.Left(zoom, window);

            model.StatusBar.Messages.Show("short");
            await UiWait.SettleAsync();
            Assert.False(message.TextLayout.TextLines.Single().HasCollapsed);

            model.StatusBar.Messages.Show(string.Concat(Enumerable.Repeat("a message that goes on ", 20)));
            await UiWait.SettleAsync();

            Assert.True(message.TextLayout.TextLines.Single().HasCollapsed, "The message is cut with an ellipsis.");
            Assert.True(ShellWindowTests.Left(message, window) + message.Bounds.Width <= zoomLeft, "The message stops before the zoom.");
            Assert.Equal(zoomLeft, ShellWindowTests.Left(zoom, window));
        });
}
