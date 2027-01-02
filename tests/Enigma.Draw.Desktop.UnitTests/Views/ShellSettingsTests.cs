using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// The shell settings in the real window: each changes it at once, and is what the next window starts with.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellSettingsTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheMenuBar_MovesIntoTheTitleBar_AndBack()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            Menu menu = window.FindControl<Menu>("MainMenu")!;
            Control bar = ShellWindowTests.Part<Control>(window, "PART_TitleBar");
            Control page = window.FindControl<Control>("DiagramsPage")!;
            double pageTop = ShellWindowTests.Top(page, window);

            await model.Shell.Preferences.SetMenuBarPlacementAsync(MenuBarPlacement.InTitleBar);
            await UiWait.SettleAsync();

            Assert.Equal(ShellMenuBarPlacement.InTitleBar, window.MenuBarPlacement);
            Assert.True(bar.IsVisualAncestorOf(menu), "The menu is in the title bar.");
            Assert.True(ShellWindowTests.Top(page, window) < pageTop, "The page has the room of the menu's row.");

            await model.Shell.Preferences.SetMenuBarPlacementAsync(MenuBarPlacement.BelowTitleBar);
            await UiWait.SettleAsync();

            Assert.False(bar.IsVisualAncestorOf(menu));
            Assert.Equal(pageTop, ShellWindowTests.Top(page, window));
        });

    [Fact]
    public void InTheTitleBar_TheWholeMenuFits_WhateverTheTitle()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            DocumentTabViewModel tab = ShellWindowTests.AddShape(model, new GeometricShape { Id = "a" });
            tab.FilePath = $"/{new string('n', 180)}.edraw";
            await model.Shell.Preferences.SetMenuBarPlacementAsync(MenuBarPlacement.InTitleBar);
            await UiWait.SettleAsync();
            TextBlock title = ShellWindowTests.Part<TextBlock>(window, "PART_Title");
            MenuItem last = window.FindControl<Menu>("MainMenu")!.Items.OfType<MenuItem>().Last();
            Control buttons = window.FindControl<Control>("ThemeButton")!;

            Assert.True(title.TextLayout.TextLines.Single().HasCollapsed, "The title ends with an ellipsis.");
            Assert.True(last.Bounds.Width > 0);
            Assert.True(
                ShellWindowTests.Left(last, window) + last.Bounds.Width <= ShellWindowTests.Left(buttons, window),
                "The last menu stands before the buttons.");

            // It is the one a press there reaches.
            SettingsPageTests.Click(window, last);
            await UiWait.UntilAsync(() => last.IsSubMenuOpen, "the last menu opened");
            last.Close();
        });

    [Theory]
    [InlineData(NavigationBarSide.Left, Dock.Left)]
    [InlineData(NavigationBarSide.Right, Dock.Right)]
    [InlineData(NavigationBarSide.Top, Dock.Top)]
    [InlineData(NavigationBarSide.Bottom, Dock.Bottom)]
    public void TheNavigationBar_GoesToTheSideAskedFor_AndStillChangesThePage(NavigationBarSide side, Dock placement)
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            Control page = window.FindControl<Control>("DiagramsPage")!;
            Control status = window.FindControl<Control>("MainStatusBar")!;

            await model.Shell.Preferences.SetNavigationBarSideAsync(side);
            await UiWait.SettleAsync();

            Rect rail = Area(window.Rail, window);
            Rect content = Area(page, window);
            Assert.Equal(placement, window.NavigationBarPlacement);
            Assert.Equal(44, side is NavigationBarSide.Left or NavigationBarSide.Right ? rail.Width : rail.Height, 2.0);
            Assert.True(side switch
            {
                NavigationBarSide.Left => rail.Right <= content.Left,
                NavigationBarSide.Right => rail.Left >= content.Right,
                NavigationBarSide.Top => rail.Bottom <= content.Top,
                _ => rail.Top >= content.Bottom,
            }, $"The bar is on the {side} of the page.");
            Assert.True(rail.Bottom <= ShellWindowTests.Top(status, window), "The bar is above the status bar.");

            SettingsPageTests.Click(window, model.Shell.SettingsItem);
            await UiWait.UntilAsync(() => SettingsPageTests.SettingsShown(window), "the settings page took the keyboard");
            SettingsPageTests.Click(window, model.Shell.DiagramsItem);
            await UiWait.UntilAsync(() => page.IsEffectivelyVisible, "the diagrams came back");
        });

    [Theory]
    [InlineData(NavigationBarDisplay.SmallIcon, NavigationDisplayMode.SmallIconWithTooltip, 44, false)]
    [InlineData(NavigationBarDisplay.SmallIconAndTitle, NavigationDisplayMode.SmallIconWithTitleBeside, 220, true)]
    [InlineData(NavigationBarDisplay.LargeIcon, NavigationDisplayMode.LargeIconWithTooltip, 56, false)]
    [InlineData(NavigationBarDisplay.LargeIconAndTitle, NavigationDisplayMode.LargeIconWithTitleBelow, 90, true)]
    public void TheNavigationBar_DrawsItsEntriesAsAskedFor(NavigationBarDisplay display, NavigationDisplayMode mode, double width, bool titles)
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            await model.Shell.Preferences.SetNavigationBarDisplayAsync(display);
            await UiWait.SettleAsync();

            Assert.Equal(mode, window.Rail.DisplayMode);
            Assert.Equal(width, window.Rail.Bounds.Width);
            Assert.Equal(titles, window.Rail.GetVisualDescendants().OfType<TextBlock>().Any(text => text.IsEffectivelyVisible && text.Text == "Diagrams"));
        });

    [Fact]
    public void TheTitle_LeavesTheTitleBar_AndStaysTheWindows()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            TextBlock title = ShellWindowTests.Part<TextBlock>(window, "PART_Title");
            Assert.True(title.IsVisible);

            await model.Shell.Preferences.SetShowWindowTitleAsync(false);
            await UiWait.SettleAsync();

            Assert.False(title.IsVisible);
            Assert.EndsWith("Enigma Draw", window.Title, StringComparison.Ordinal);
        });

    [Fact]
    public void TheStatusBar_Goes_AndThePageTakesItsRoom()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            Control bar = window.FindControl<Control>("MainStatusBar")!;
            Control page = window.FindControl<Control>("DiagramsPage")!;
            Assert.True(Area(page, window).Bottom < window.Bounds.Height);

            await model.Shell.Preferences.SetShowStatusBarAsync(false);
            await UiWait.SettleAsync();

            Assert.False(bar.IsEffectivelyVisible);
            Assert.Equal(window.Bounds.Height, Area(page, window).Bottom);
        });

    [Fact]
    public void EveryChange_IsThereAtTheNextStart()
    {
        using TempFolder folder = new();

        ShellWindowTests.Run(fixture, folder, async (window, model) =>
        {
            ShellPreferences preferences = model.Shell.Preferences;
            await preferences.SetMenuBarPlacementAsync(MenuBarPlacement.InTitleBar);
            await preferences.SetNavigationBarSideAsync(NavigationBarSide.Right);
            await preferences.SetNavigationBarDisplayAsync(NavigationBarDisplay.LargeIconAndTitle);
            await preferences.SetShowWindowTitleAsync(false);
            await preferences.SetShowStatusBarAsync(false);
            await preferences.SetWindowCornerRadiusAsync(0);
            await UiWait.SettleAsync();

            Assert.Equal(default, window.CornerRadius);
        });

        ShellWindowTests.Run(fixture, folder, (window, _) =>
        {
            Assert.Equal(ShellMenuBarPlacement.InTitleBar, window.MenuBarPlacement);
            Assert.Equal((Dock.Right, NavigationDisplayMode.LargeIconWithTitleBelow), (window.NavigationBarPlacement, window.Rail.DisplayMode));
            Assert.Equal(90, window.Rail.Bounds.Width);
            Assert.False(window.IsTitleVisible);
            Assert.False(window.FindControl<Control>("MainStatusBar")!.IsVisible);
            Assert.Equal(default, window.CornerRadius);

            return Task.CompletedTask;
        });
    }

    private static Rect Area(Visual visual, MainWindow window) => new(visual.TranslatePoint(default, window)!.Value, visual.Bounds.Size);
}
