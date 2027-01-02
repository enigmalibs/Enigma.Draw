using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.Views;
using Enigma.Icons.Avalonia;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

/// <summary>
/// The three buttons on the right of the title bar, in the real window.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class TitleBarButtonsTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheyAreOnTheRight_InOrder_BeforeTheWindowsOwn_AndEachSaysWhatItDoes()
        => ShellWindowTests.Run(fixture, (window, _) =>
        {
            Control bar = ShellWindowTests.Part<Control>(window, "PART_TitleBar");
            ShellTitleBarButton[] buttons = [Button(window, "ThemeButton"), Button(window, "AboutButton"), Button(window, "SettingsButton")];
            double minimize = ShellWindowTests.Left(ShellWindowTests.Part<Control>(window, "PART_MinimizeButton"), window);

            Assert.All(buttons, button =>
            {
                Assert.True(bar.IsVisualAncestorOf(button));
                Assert.True(ShellWindowTests.Left(button, window) > window.Bounds.Width / 2);
                Assert.True(ShellWindowTests.Left(button, window) + button.Bounds.Width <= minimize);
                Assert.Single(button.GetVisualDescendants().OfType<Icon>(), icon => icon.IsEffectivelyVisible);
                Assert.False(string.IsNullOrEmpty(ToolTip.GetTip(button) as string));
                Assert.False(string.IsNullOrEmpty(AutomationProperties.GetName(button)));
            });
            Assert.Equal(buttons, buttons.OrderBy(button => ShellWindowTests.Left(button, window)));

            return Task.CompletedTask;
        });

    [Fact]
    public void TheThemeButton_SwitchesBackAndForth_WithItsIconAndItsTooltip()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            ShellTitleBarButton button = Button(window, "ThemeButton");

            try
            {
                await model.Settings.SetThemeAsync(AppTheme.Light);
                await UiWait.SettleAsync();
                Assert.Equal(("Moon", "Switch to the dark theme"), (IconOf(button), ToolTip.GetTip(button)));

                SettingsPageTests.Click(window, button);
                await UiWait.UntilAsync(() => window.ActualThemeVariant == ThemeVariant.Dark, "the window is dark");
                await UiWait.SettleAsync();
                Assert.Equal(AppTheme.Dark, model.Settings.Theme);
                Assert.Equal(("Sun", "Switch to the light theme"), (IconOf(button), ToolTip.GetTip(button)));
                Assert.Equal("Switch to the light theme", AutomationProperties.GetName(button));

                SettingsPageTests.Click(window, button);
                await UiWait.UntilAsync(() => window.ActualThemeVariant == ThemeVariant.Light, "the window is light again");
                Assert.Equal(AppTheme.Light, model.Settings.Theme);
            }
            finally
            {
                // The test application is shared: back to the theme it had.
                await model.Settings.SetThemeAsync(AppTheme.System);
            }
        });

    [Fact]
    public void TheAboutButton_OpensTheAboutDialog()
        => ShellWindowTests.Run(fixture, async (window, _) =>
        {
            SettingsPageTests.Click(window, Button(window, "AboutButton"));
            await UiWait.UntilAsync(() => window.DialogHost.IsOpen, "the About dialog is open");

            Assert.IsType<AboutView>(window.DialogHost.Content);

            SettingsPageTests.Press(window, Key.Escape, PhysicalKey.Escape, RawInputModifiers.None);
            await UiWait.UntilAsync(() => !window.DialogHost.IsOpen, "the About dialog is closed");
        });

    [Fact]
    public void TheSettingsButton_ShowsTheSettingsPage()
        => ShellWindowTests.Run(fixture, async (window, model) =>
        {
            SettingsPageTests.Click(window, Button(window, "SettingsButton"));
            await UiWait.UntilAsync(() => SettingsPageTests.SettingsShown(window), "the settings page took the keyboard");

            Assert.True(model.Shell.IsSettingsPage);
            Assert.Same(model.Shell.SettingsItem, window.Rail.SelectedItem);
        });

    private static ShellTitleBarButton Button(MainWindow window, string name) => window.FindControl<ShellTitleBarButton>(name)!;

    private static string IconOf(Visual button)
        => button.GetVisualDescendants().OfType<Icon>().Single(icon => icon.IsEffectivelyVisible).Kind.ToString()!;
}
