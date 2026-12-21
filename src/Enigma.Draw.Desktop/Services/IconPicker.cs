using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The icon picker, shown in the window's content dialog at <see cref="IconPickerSizing.Fraction"/> of
/// the window's size, following the window while it is open. The dialog's own size settings are put
/// back once it closes, so the other dialogs keep theirs.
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
        DialogSizes? saved = null;
        TopLevel? window = null;

        void Fit()
        {
            if (host is not null && saved is not null && window is not null)
            {
                Size size = IconPickerSizing.DialogSize(window.Bounds.Size, saved.MinWidth, saved.MinHeight);
                host.DialogMaxWidth = double.PositiveInfinity;
                host.DialogMaxHeight = double.PositiveInfinity;
                host.DialogWidth = size.Width;
                host.DialogHeight = size.Height;
            }
        }

        void OnWindowChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.BoundsProperty)
            {
                Fit();
            }
        }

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

                saved = DialogSizes.Of(dialog);
                window = TopLevel.GetTopLevel(dialog);
                Fit();

                if (window is not null)
                {
                    window.PropertyChanged += OnWindowChanged;
                }
            });

            return result == DialogResult.Primary ? picker.Choice : null;
        }
        finally
        {
            picker.PropertyChanged -= OnChanged;

            if (window is not null)
            {
                window.PropertyChanged -= OnWindowChanged;
            }

            if (host is not null)
            {
                saved?.Restore(host);
            }
        }
    }

    // The dialog's size settings, which every dialog shares: taken before the picker changes them,
    // and put back after.
    private sealed record DialogSizes(double Width, double Height, double MinWidth, double MaxWidth, double MinHeight, double MaxHeight)
    {
        public static DialogSizes Of(ContentDialog dialog)
            => new(dialog.DialogWidth, dialog.DialogHeight, dialog.DialogMinWidth, dialog.DialogMaxWidth, dialog.DialogMinHeight, dialog.DialogMaxHeight);

        public void Restore(ContentDialog dialog)
        {
            dialog.DialogWidth = Width;
            dialog.DialogHeight = Height;
            dialog.DialogMinWidth = MinWidth;
            dialog.DialogMaxWidth = MaxWidth;
            dialog.DialogMinHeight = MinHeight;
            dialog.DialogMaxHeight = MaxHeight;
        }
    }
}
