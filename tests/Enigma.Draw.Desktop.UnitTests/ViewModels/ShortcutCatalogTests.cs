using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

[Collection(HeadlessCollection.Name)]
public sealed class ShortcutCatalogTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheGroups_AreTheFiveInOrder_NoneEmpty()
    {
        Assert.Equal(["File", "Edit", "View", "Arrange", "Canvas"], ShortcutCatalog.Groups.Select(group => group.Name));
        Assert.All(ShortcutCatalog.Groups, group => Assert.NotEmpty(group.Entries));
        Assert.All(ShortcutCatalog.Groups.SelectMany(group => group.Entries), entry =>
        {
            Assert.False(string.IsNullOrWhiteSpace(entry.Keys));
            Assert.False(string.IsNullOrWhiteSpace(entry.Action));
        });
    }

    [Fact]
    public void NoKeys_AreListedTwiceInAGroup()
        => Assert.All(ShortcutCatalog.Groups, group =>
            Assert.Equal(group.Entries.Count, group.Entries.Select(entry => entry.Keys).Distinct().Count()));

    [Fact]
    public void EveryKeyBindingOfTheWindow_IsListed()
        => fixture.Run(() =>
        {
            HashSet<string> listed = [.. ShortcutCatalog.Groups.SelectMany(group => group.Entries).SelectMany(entry => entry.Keys.Split(" / "))];

            string[] missing = [.. new MainWindow().KeyBindings.Select(binding => Normalize(binding.Gesture)).Where(keys => !listed.Contains(keys))];

            Assert.Empty(missing);
        });

    [Theory]
    [InlineData(Key.OemPlus, KeyModifiers.Control, "Ctrl++")]
    [InlineData(Key.Subtract, KeyModifiers.Control, "Ctrl+-")]
    [InlineData(Key.D0, KeyModifiers.Control, "Ctrl+0")]
    [InlineData(Key.Tab, KeyModifiers.Control | KeyModifiers.Shift, "Ctrl+Shift+Tab")]
    [InlineData(Key.F1, KeyModifiers.None, "F1")]
    public void Gestures_AreWrittenAsTheReferenceWritesThem(Key key, KeyModifiers modifiers, string expected)
        => Assert.Equal(expected, Normalize(new KeyGesture(key, modifiers)));

    // Ctrl, Shift, Alt, then the key; the number row and the keypad both read as the digit or sign.
    private static string Normalize(KeyGesture gesture)
    {
        List<string> parts = [];

        if (gesture.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            parts.Add("Ctrl");
        }

        if (gesture.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            parts.Add("Shift");
        }

        if (gesture.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            parts.Add("Alt");
        }

        parts.Add(gesture.Key switch
        {
            Key.OemPlus or Key.Add => "+",
            Key.OemMinus or Key.Subtract => "-",
            Key.OemComma => ",",
            >= Key.D0 and <= Key.D9 => ((int)(gesture.Key - Key.D0)).ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => gesture.Key.ToString(),
        });

        return string.Join('+', parts);
    }
}
