using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class IconPickerViewTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void TheList_ShowsTheResults_AndSelectingPicks()
        => fixture.Run(() =>
        {
            IconPickerViewModel picker = new();
            IconPickerView view = new() { DataContext = picker };
            Window window = new() { Content = view, Width = 600, Height = 500 };
            window.Show();
            window.UpdateLayout();

            ListBox list = view.FindControl<ListBox>("IconList")!;
            Assert.Equal(300, list.ItemCount);

            view.FindControl<TextBox>("SearchBox")!.Text = "lightbulb";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(picker.Results.Count, list.ItemCount);

            list.SelectedIndex = 0;
            Assert.Equal(picker.Results[0], picker.Selected);
            Assert.NotNull(picker.Choice);

            window.Close();
        });
}
