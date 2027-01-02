using System.Collections.Generic;
using System.Linq;
using Avalonia.Automation;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

/// <summary>
/// Which page is shown, and what the navigation bar is given.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ShellViewModelTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void ItStartsOnTheDiagrams_WithTheSettingsInTheFooter()
        => fixture.Run(() =>
        {
            ShellViewModel shell = NewShell(new ActiveSession());

            Assert.True(shell.IsDiagramsPage);
            Assert.False(shell.IsSettingsPage);
            Assert.Equal(["Diagrams"], HeadersOf(shell.Items));
            Assert.Equal(["Settings"], HeadersOf(shell.FooterItems));
            Assert.All([shell.DiagramsItem, shell.SettingsItem], item =>
            {
                Assert.NotNull(item.IconData);
                Assert.Equal(item.Header, AutomationProperties.GetName(item));
            });
        });

    [Fact]
    public void ChangingThePage_CommitsTheTextBeingTypedFirst_AndIsAnnounced()
        => fixture.Run(() =>
        {
            ActiveSession active = new();
            ShellViewModel shell = NewShell(active);
            List<bool> shownAtCommit = [];
            active.PendingInputCommitter = () => shownAtCommit.Add(shell.IsDiagramsPage);
            List<string?> announced = [];
            shell.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

            shell.ShowSettingsCommand.Execute(null);

            Assert.True(shell.IsSettingsPage);
            Assert.Equal([true], shownAtCommit);
            Assert.Equal(["SelectedItem", "IsDiagramsPage", "IsSettingsPage"], announced);

            // Already there.
            shell.ShowSettings();
            Assert.Single(shownAtCommit);
            Assert.Equal(3, announced.Count);

            shell.ShowDiagrams();
            Assert.True(shell.IsDiagramsPage);
        });

    [Fact]
    public void NoSelection_IsNotAChoice()
        => fixture.Run(() =>
        {
            ShellViewModel shell = NewShell(new ActiveSession());
            shell.ShowSettings();

            shell.SelectedItem = null;
            shell.SelectedItem = new NavigationItem();

            Assert.Same(shell.SettingsItem, shell.SelectedItem);
        });

    private static ShellViewModel NewShell(ActiveSession active)
    {
        using TempFolder folder = new();

        return new(active, new ShellPreferences(SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName)).Config, new FakeSettingsWriter()));
    }

    private static IEnumerable<string?> HeadersOf(IEnumerable<NavigationItem> items) => items.Select(item => item.Header);
}
