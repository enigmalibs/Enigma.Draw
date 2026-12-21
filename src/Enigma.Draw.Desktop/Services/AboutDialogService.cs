using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The About dialog, in the window's content dialog.
/// </summary>
public sealed class AboutDialogService : IAboutDialogService
{
    private readonly IContentDialogService _dialogs;

    /// <summary>
    /// Initializes a new instance of the <see cref="AboutDialogService"/> class.
    /// </summary>
    /// <param name="dialogs">The dialog host.</param>
    public AboutDialogService(IContentDialogService dialogs)
        => _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));

    /// <inheritdoc />
    public async Task ShowAsync()
    {
        AboutView view = new() { DataContext = new AboutViewModel() };

        // The service resets the host before configuring it, so only what this dialog has is set.
        await _dialogs.ShowAsync(dialog =>
        {
            dialog.Title = "About Enigma Draw";
            dialog.Content = view;

            // One button, and it only dismisses: the dialog asks nothing.
            dialog.CloseButtonText = "Close";
            dialog.DefaultButton = DefaultButton.Close;
        });
    }
}
