using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The keyboard and mouse reference, in the window's content dialog.
/// </summary>
public sealed class HelpDialogService : IHelpDialogService
{
    private readonly IContentDialogService _dialogs;
    private readonly Func<ShortcutsViewModel> _createViewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="HelpDialogService"/> class.
    /// </summary>
    /// <param name="dialogs">The dialog host.</param>
    /// <param name="createViewModel">Makes the reference's view-model.</param>
    public HelpDialogService(IContentDialogService dialogs, Func<ShortcutsViewModel> createViewModel)
    {
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _createViewModel = createViewModel ?? throw new ArgumentNullException(nameof(createViewModel));
    }

    /// <inheritdoc />
    public async Task ShowAsync()
    {
        ShortcutsView view = new() { DataContext = _createViewModel() };

        await _dialogs.ShowAsync(dialog =>
        {
            dialog.Title = "Keyboard & mouse";
            dialog.Content = view;

            // One button, and it only dismisses; the view takes the focus, so Esc closes the dialog too.
            dialog.CloseButtonText = "Close";
            dialog.DefaultButton = DefaultButton.Close;
        });
    }
}
