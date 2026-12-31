using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

[Collection(HeadlessCollection.Name)]
public sealed class UnsavedChangesPromptTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData("Save", UnsavedChangesChoice.Save)]
    [InlineData("Don't save", UnsavedChangesChoice.Discard)]
    [InlineData("Cancel", UnsavedChangesChoice.Cancel)]
    public void EachButton_GivesItsAnswer(string caption, UnsavedChangesChoice expected)
        => fixture.RunAsync(async () =>
        {
            (Window window, ContentDialog dialog, Task<UnsavedChangesChoice> answer) = await AskAsync();
            Assert.Equal("Do you want to save the changes you made to flow.edraw?", dialog.Content);
            Assert.Equal(DefaultButton.Primary, dialog.DefaultButton);

            Button button = dialog.GetVisualDescendants().OfType<Button>().Single(candidate => Equals(candidate.Content, caption));
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Equal(expected, await answer);
            window.Close();
        });

    [Fact]
    public void ADialogClosedWithoutAnAnswer_Cancels()
        => fixture.RunAsync(async () =>
        {
            (Window window, ContentDialog dialog, Task<UnsavedChangesChoice> answer) = await AskAsync();

            await dialog.HideAsync();

            Assert.Equal(UnsavedChangesChoice.Cancel, await answer);
            window.Close();
        });

    private static async Task<(Window Window, ContentDialog Dialog, Task<UnsavedChangesChoice> Answer)> AskAsync()
    {
        ContentDialog dialog = new();
        Window window = new() { Content = dialog, Width = 800, Height = 600 };
        window.Show();
        ContentDialogService dialogs = new();
        dialogs.RegisterHost(dialog);

        Task<UnsavedChangesChoice> answer = new UnsavedChangesPrompt(dialogs).AskAsync("flow.edraw");
        await UiWait.UntilAsync(() => dialog.GetVisualDescendants().OfType<Button>().Any(button => Equals(button.Content, "Save")), "the buttons are there");

        return (window, dialog, answer);
    }
}
