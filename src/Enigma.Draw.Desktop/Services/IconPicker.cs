using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The icon picker, shown in the window's content dialog.
/// </summary>
public sealed class IconPicker : IIconPicker
{
    private readonly IContentDialogService _dialogs;
    private readonly Func<IconPickerViewModel> _createViewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="IconPicker"/> class.
    /// </summary>
    /// <param name="dialogs">The content dialog.</param>
    /// <param name="createViewModel">Makes a fresh picker view-model for each pick.</param>
    public IconPicker(IContentDialogService dialogs, Func<IconPickerViewModel> createViewModel)
    {
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _createViewModel = createViewModel ?? throw new ArgumentNullException(nameof(createViewModel));
    }

    /// <inheritdoc />
    public async Task<IconChoice?> PickAsync(IconChoice? current)
    {
        IconPickerViewModel picker = _createViewModel();
        picker.Preselect(current);
        ContentDialog? host = null;

        void OnChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (host is not null && e.PropertyName == nameof(IconPickerViewModel.Selected))
            {
                host.IsPrimaryButtonEnabled = picker.Selected is not null;
            }
        }

        picker.PropertyChanged += OnChanged;

        try
        {
            DialogResult result = await _dialogs.ShowAsync(dialog =>
            {
                host = dialog;
                dialog.Title = "Choose an icon";
                dialog.Content = new IconPickerView { DataContext = picker };
                dialog.PrimaryButtonText = "OK";
                dialog.CloseButtonText = "Cancel";
                dialog.DefaultButton = DefaultButton.Primary;
                dialog.IsPrimaryButtonEnabled = picker.Selected is not null;
            });

            return result == DialogResult.Primary ? picker.Choice : null;
        }
        finally
        {
            picker.PropertyChanged -= OnChanged;
        }
    }
}
