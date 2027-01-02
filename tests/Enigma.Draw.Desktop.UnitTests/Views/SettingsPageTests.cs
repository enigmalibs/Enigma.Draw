using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// The navigation bar and the settings page in the real window: what the bar looks like, what shows the page and what
/// leaves it, and the page's controls changing the same settings the menus do.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class SettingsPageTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheBar_IsNarrowOnTheLeft_BetweenTheMenuAndTheStatusBar_WithIconsAndNoText()
        => ShellWindowTests.Run(fixture, (window, _) =>
        {
            NavigationView rail = window.Rail;
            Control menu = window.FindControl<Menu>("MainMenu")!;
            Control status = window.FindControl<ShellStatusBar>("MainStatusBar")!;

            Assert.Same(rail, window.NavigationBar);
            Assert.Equal(Dock.Left, window.NavigationBarPlacement);
            Assert.Equal(NavigationDisplayMode.SmallIconWithTooltip, rail.DisplayMode);
            Assert.Equal(0, ShellWindowTests.Left(rail, window));
            Assert.Equal(44, rail.Bounds.Width);
            Assert.True(ShellWindowTests.Top(rail, window) >= ShellWindowTests.Top(menu, window) + menu.Bounds.Height, "The bar starts under the menu.");
            Assert.True(ShellWindowTests.Top(rail, window) + rail.Bounds.Height <= ShellWindowTests.Top(status, window) + 0.5, "The bar stops above the status bar.");

            NavigationItem[] items = [.. rail.GetVisualDescendants().OfType<NavigationItem>().OrderBy(item => ShellWindowTests.Top(item, window))];
            Assert.Equal(["Diagrams", "Settings"], items.Select(item => item.Header));
            Assert.True(items[0].TranslatePoint(default, rail)!.Value.Y < rail.Bounds.Height / 2);
            Assert.True(items[1].TranslatePoint(default, rail)!.Value.Y > rail.Bounds.Height / 2);
            Assert.All(items, item =>
            {
                Assert.DoesNotContain(item.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible);
                Assert.Equal(item.Header, ToolTip.GetTip(item));
                Assert.Equal(item.Header, AutomationProperties.GetName(item));
            });

            return Task.CompletedTask;
        });

    [Fact]
    public void AClickOnTheBar_ShowsTheSettings_ThenTheDiagramsAsTheyWere()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            DocumentTabViewModel tab = ShellWindowTests.AddShape(model, new GeometricShape { Id = "a", X = 50, Y = 50 });
            model.View.PaletteWidth = 240;
            tab.Session.Viewport.ZoomTo(2);
            await UiWait.SettleAsync();
            (Point2D topLeft, double zoom) before = (tab.Session.Viewport.ToWorld(default), tab.Session.Viewport.Zoom);
            DiagramCanvas canvas = Canvas(window);
            Assert.Null(window.SettingsPage);

            Click(window, model.Shell.SettingsItem);
            await UiWait.UntilAsync(() => SettingsShown(window), "the settings page took the keyboard");

            Assert.True(model.Shell.IsSettingsPage);
            Assert.False(canvas.IsEffectivelyVisible);
            SettingsPageView page = window.SettingsPage!;
            SettingsCardExpander[] cards = [.. page.GetVisualDescendants().OfType<SettingsCardExpander>()];
            Assert.Equal(["Appearance", "Shell", "Canvas and panels", "Export"], cards.Select(card => card.Header));
            Assert.All(cards, card => Assert.True(card.IsExpanded));

            Click(window, model.Shell.DiagramsItem);
            await UiWait.UntilAsync(() => canvas.IsKeyboardFocusWithin, "the canvas took the keyboard");

            Assert.False(page.IsEffectivelyVisible);
            Assert.Same(canvas, Canvas(window));
            Assert.Same(tab, model.Workspace.ActiveTab);
            Assert.Equal(before, (tab.Session.Viewport.ToWorld(default), tab.Session.Viewport.Zoom));
            Assert.Equal(["a"], tab.Session.Editor.SelectedShapes.Select(shape => shape.Id));
            Assert.Equal(240, window.FindControl<PaletteView>("Palette")!.Bounds.Width);

            // The page is kept.
            model.Shell.ShowSettings();
            await UiWait.UntilAsync(() => SettingsShown(window), "the settings page took the keyboard again");
            Assert.Same(page, window.SettingsPage);
        });

    [Fact]
    public void AllSettings_IsTheSettingsMenusLastItem_OnCtrlComma_AndEscGoesBack()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            ShellWindowTests.AddShape(model, new GeometricShape { Id = "a" });
            MenuItem item = window.FindControl<MenuItem>("AllSettingsItem")!;
            MenuItem settings = window.FindControl<Menu>("MainMenu")!.Items.OfType<MenuItem>().Single(menu => (string?)menu.Header == "_Settings");

            Assert.Same(item, settings.Items[^1]);
            Assert.Equal(new KeyGesture(Key.OemComma, KeyModifiers.Control), item.InputGesture);

            await UiWait.SettleAsync();

            // Through the open menu, which gives the keyboard back to what had it as it closes.
            Canvas(window).Focus();
            settings.Open();
            await UiWait.UntilAsync(() => item.IsEffectivelyVisible && item.Bounds.Width > 0, "the Settings menu is open");
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await UiWait.UntilAsync(() => SettingsShown(window), "the settings page took the keyboard");

            Press(window, Key.Escape, PhysicalKey.Escape, RawInputModifiers.None);
            await UiWait.UntilAsync(() => model.Shell.IsDiagramsPage && Canvas(window).IsKeyboardFocusWithin, "Esc went back to the canvas");

            Press(window, Key.OemComma, PhysicalKey.Comma, RawInputModifiers.Control);
            await UiWait.UntilAsync(() => SettingsShown(window), "Ctrl+, showed the settings page");
        });

    [Fact]
    public void WithoutADiagram_TheWindowTakesTheKeyboardBack_SoItsShortcutsWork()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            model.Shell.ShowSettings();
            await UiWait.UntilAsync(() => SettingsShown(window), "the settings page took the keyboard");

            Press(window, Key.Escape, PhysicalKey.Escape, RawInputModifiers.None);
            await UiWait.SettleAsync();
            Assert.True(model.Shell.IsDiagramsPage);

            Press(window, Key.OemComma, PhysicalKey.Comma, RawInputModifiers.Control);
            await UiWait.UntilAsync(() => SettingsShown(window), "Ctrl+, showed the settings page");
        });

    [Fact]
    public void EveryRow_ShowsItsSetting_ChangesIt_AndSavesIt()
    {
        using TempFolder folder = new();

        ShellWindowTests.Run(fixture, folder, async (window, model) =>
        {
            SettingsPageView page = await ShowSettingsAsync(window, model);
            ComboBox theme = page.FindControl<ComboBox>("ThemeChoice")!;
            ComboBox scale = page.FindControl<ComboBox>("ExportScaleChoice")!;
            ComboBox background = page.FindControl<ComboBox>("ExportBackgroundChoice")!;
            ComboBox colours = page.FindControl<ComboBox>("ExportThemeChoice")!;
            ToggleSwitch[] switches = [.. Switches.Select(name => page.FindControl<ToggleSwitch>(name)!)];

            Assert.Equal(AppTheme.System, theme.SelectedItem);
            Assert.Equal(2, scale.SelectedItem);
            Assert.Equal(ExportBackground.Solid, background.SelectedItem);
            Assert.Equal(ExportTheme.SameAsApp, colours.SelectedItem);
            Assert.All(switches, toggle => Assert.True(toggle.IsChecked));

            theme.SelectedItem = AppTheme.Dark;
            scale.SelectedItem = 3;
            background.SelectedItem = ExportBackground.Transparent;
            colours.SelectedItem = ExportTheme.Light;
            Array.ForEach(switches, toggle => toggle.IsChecked = false);

            string path = folder.PathOf(AppPaths.SettingsFileName);
            await UiWait.UntilAsync(
                () => File.Exists(path) && !SettingsLoader.Load(path).Config.Value.ShowInspector,
                "the last change is in the settings file");
            AppSettings saved = SettingsLoader.Load(path).Config.Value;

            Assert.Equal(AppTheme.Dark, saved.Theme);
            Assert.Equal(3, saved.ExportScale);
            Assert.Equal(ExportBackground.Transparent, saved.ExportBackground);
            Assert.Equal(ExportTheme.Light, saved.ExportTheme);
            Assert.False(saved.ShowGrid);
            Assert.False(saved.ShowConnectionHandles);
            Assert.False(saved.ShowPalette);

            // The menus mark a choice once it is written.
            await UiWait.UntilAsync(() => Current(model.Settings.ExportScaleChoices) is ["3×"], "the menu marks the scale");
            await UiWait.UntilAsync(() => Current(model.Settings.ThemeChoices) is ["Dark"], "the menu marks the theme");

            // The test application is shared: back to the theme it had.
            await model.Settings.SetThemeAsync(AppTheme.System);
        });
    }

    [Fact]
    public void EveryRow_FollowsTheMenus()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            SettingsPageView page = await ShowSettingsAsync(window, model);

            await model.View.ToggleGridCommand.ExecuteAsync(null);
            await model.View.TogglePaletteCommand.ExecuteAsync(null);
            await model.View.ToggleInspectorCommand.ExecuteAsync(null);
            await model.Settings.ToggleConnectionHandlesCommand.ExecuteAsync(null);
            await model.Settings.ExportScaleChoices.ChooseAsync("4×");
            await model.Settings.ExportBackgroundChoices.ChooseAsync("Transparent");
            await model.Settings.ExportThemeChoices.ChooseAsync("Dark");
            await model.Settings.ThemeChoices.ChooseAsync("Light");
            await UiWait.SettleAsync();

            Assert.All(Switches, name => Assert.False(page.FindControl<ToggleSwitch>(name)!.IsChecked));
            Assert.Equal(4, page.FindControl<ComboBox>("ExportScaleChoice")!.SelectedItem);
            Assert.Equal(ExportBackground.Transparent, page.FindControl<ComboBox>("ExportBackgroundChoice")!.SelectedItem);
            Assert.Equal(ExportTheme.Dark, page.FindControl<ComboBox>("ExportThemeChoice")!.SelectedItem);
            Assert.Equal(AppTheme.Light, page.FindControl<ComboBox>("ThemeChoice")!.SelectedItem);

            await model.Settings.SetThemeAsync(AppTheme.System);
        });

    [Fact]
    public void EveryShellRow_ShowsItsSetting_AndChangesTheWindow()
    {
        using TempFolder folder = new();

        ShellWindowTests.Run(fixture, folder, async (window, model) =>
        {
            SettingsPageView page = await ShowSettingsAsync(window, model);
            ComboBox menu = page.FindControl<ComboBox>("MenuBarChoice")!;
            ComboBox side = page.FindControl<ComboBox>("NavigationSideChoice")!;
            ComboBox display = page.FindControl<ComboBox>("NavigationDisplayChoice")!;
            ComboBox radius = page.FindControl<ComboBox>("CornerRadiusChoice")!;
            ToggleSwitch title = page.FindControl<ToggleSwitch>("TitleSwitch")!;
            ToggleSwitch status = page.FindControl<ToggleSwitch>("StatusBarSwitch")!;

            Assert.Equal((MenuBarPlacement.BelowTitleBar, NavigationBarSide.Left), (menu.SelectedItem, side.SelectedItem));
            Assert.Equal((NavigationBarDisplay.SmallIcon, 6), (display.SelectedItem, radius.SelectedItem));
            Assert.Equal((true, true), (title.IsChecked, status.IsChecked));

            menu.SelectedItem = MenuBarPlacement.InTitleBar;
            side.SelectedItem = NavigationBarSide.Right;
            display.SelectedItem = NavigationBarDisplay.LargeIconAndTitle;
            radius.SelectedItem = 12;
            title.IsChecked = false;
            status.IsChecked = false;
            await UiWait.SettleAsync();

            Assert.Equal(ShellMenuBarPlacement.InTitleBar, window.MenuBarPlacement);
            Assert.Equal((Dock.Right, NavigationDisplayMode.LargeIconWithTitleBelow), (window.NavigationBarPlacement, window.Rail.DisplayMode));
            Assert.Equal(new CornerRadius(12), window.CornerRadius);
            Assert.False(window.IsTitleVisible);
            Assert.False(window.FindControl<ShellStatusBar>("MainStatusBar")!.IsVisible);
            Assert.True(model.Shell.IsSettingsPage);
            Assert.Same(page, window.SettingsPage);

            string path = folder.PathOf(AppPaths.SettingsFileName);
            await UiWait.UntilAsync(
                () => File.Exists(path) && !SettingsLoader.Load(path).Config.Value.ShowStatusBar,
                "the last change is in the settings file");
        });
    }

    [Fact]
    public void TheCornerRadius_IsOfferedOnLinuxOnly_WithEveryRadiusAllowed()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            SettingsPageView page = await ShowSettingsAsync(window, model);

            Assert.Equal(OperatingSystem.IsLinux(), page.FindControl<Grid>("CornerRadiusRow")!.IsVisible);
            Assert.Equal(Enumerable.Range(0, 17), model.SettingsPage.WindowCornerRadii);
        });

    [Fact]
    public void TheTextBeingTypedOnTheCanvas_IsKept_WhenTheSettingsAreShown()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            DocumentTabViewModel tab = ShellWindowTests.AddShape(model, new GeometricShape { Id = "a", X = 50, Y = 50, Text = "Old" });
            await UiWait.SettleAsync();
            tab.Session.Interaction.RequestTextEdit();
            await UiWait.SettleAsync();
            window.KeyTextInput("New");

            Press(window, Key.OemComma, PhysicalKey.Comma, RawInputModifiers.Control);
            await UiWait.UntilAsync(() => SettingsShown(window), "the settings page took the keyboard");

            Assert.Equal("New", ((GeometricShape)tab.Session.Editor.Document.Shapes[0]).Text);
            tab.Session.Editor.MarkSaved();
        });

    private static readonly string[] Switches = ["GridSwitch", "HandlesSwitch", "PaletteSwitch", "InspectorSwitch"];

    internal static async Task<SettingsPageView> ShowSettingsAsync(MainWindow window, MainWindowViewModel model)
    {
        model.Shell.ShowSettings();
        await UiWait.UntilAsync(() => SettingsShown(window), "the settings page took the keyboard");

        return window.SettingsPage!;
    }

    internal static bool SettingsShown(MainWindow window) => window.SettingsPage is { IsEffectivelyVisible: true, IsKeyboardFocusWithin: true };

    internal static DiagramCanvas Canvas(MainWindow window) => window.GetVisualDescendants().OfType<DiagramCanvas>().Single();

    internal static void Press(MainWindow window, Key key, PhysicalKey physical, RawInputModifiers modifiers)
    {
        window.KeyPress(key, modifiers, physical, null);
        window.KeyRelease(key, modifiers, physical, null);
    }

    internal static void Click(MainWindow window, Control control)
    {
        Point centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
    }

    private static string[] Current(IEnumerable<MenuChoice> choices)
        => [.. choices.Where(choice => choice.IsCurrent).Select(choice => choice.Header.Replace("_", string.Empty, StringComparison.Ordinal))];
}
