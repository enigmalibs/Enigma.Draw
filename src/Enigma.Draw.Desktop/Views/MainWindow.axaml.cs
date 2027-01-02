using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Draw.Desktop.ViewModels;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The application's single window: the title bar, the menu bar, the navigation bar and its two pages, and
/// the status bar.
/// </summary>
public partial class MainWindow : ShellWindow
{
    // Set once the user has answered every unsaved-changes question, so the Close() that follows the
    // answers is let through rather than asked about again.
    private bool _closeConfirmed;

    // A command rather than a task nobody awaits: what it throws reaches the application's error handler.
    private readonly AsyncRelayCommand<MainWindowViewModel> _confirmAndClose;

    private MainWindowViewModel? _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        Rail = AddRail();
        SettingsHost.KeyDown += OnSettingsKeyDown;
        _confirmAndClose = new AsyncRelayCommand<MainWindowViewModel>(ConfirmAndCloseAsync);

        // Tab cycles inside the dialog rather than leaving it for the window behind.
        KeyboardNavigation.SetTabNavigation(DialogHost, KeyboardNavigationMode.Cycle);
        DialogHost.DialogMinWidth = 360;
        DialogHost.DialogMaxWidth = 860;
        DialogHost.DialogMaxHeight = 640;
        DialogHost.PropertyChanged += OnDialogHostPropertyChanged;
    }

    /// <summary>
    /// Gets the navigation bar: the diagrams at its start, the settings at its end.
    /// </summary>
    internal NavigationView Rail { get; }

    /// <summary>
    /// Gets the settings page, or <see langword="null"/> until it is first shown.
    /// </summary>
    internal SettingsPageView? SettingsPage => SettingsHost.Content as SettingsPageView;

    /// <summary>
    /// Puts the text being typed, on the canvas or in the inspector, into the document.
    /// </summary>
    internal void CommitPendingInput()
    {
        Workspace.CommitPendingInput();
        Inspector.CommitPendingInput();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.Shell.PropertyChanged -= OnShellPropertyChanged;
        }

        _viewModel = DataContext as MainWindowViewModel;

        if (_viewModel is not null)
        {
            _viewModel.Shell.PropertyChanged += OnShellPropertyChanged;
            BuildPage(_viewModel);
        }

        base.OnDataContextChanged(e);
    }

    /// <inheritdoc />
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        // Before the question whether anything is unsaved: the text being typed would be.
        CommitPendingInput();

        if (e.Cancel || _closeConfirmed || DataContext is not MainWindowViewModel { MustConfirmClose: true } viewModel)
        {
            return;
        }

        // The questions are asynchronous and Closing is not: the close is cancelled, the questions
        // asked, and the window closed again once every one has been answered with something other
        // than Cancel.
        e.Cancel = true;

        if (!_confirmAndClose.IsRunning)
        {
            _confirmAndClose.Execute(viewModel);
        }
    }

    private async Task ConfirmAndCloseAsync(MainWindowViewModel? viewModel)
    {
        if (viewModel is not null && await viewModel.Workspace.TryCloseAllAsync())
        {
            _closeConfirmed = true;
            Close();
        }
    }

    // No navigation service: the library's would take the diagrams page out of the window. The bar only says which page is
    // asked for.
    private NavigationView AddRail()
    {
        NavigationView? rail = null;

        this.AddNavigationBar(options => rail = options.View);

        rail!.Name = nameof(Rail);
        Bind(NavigationBarPlacementProperty, CompiledBinding.Create((MainWindowViewModel viewModel) => viewModel.Shell.Preferences.NavigationBarDock));
        rail.Bind(NavigationView.DisplayModeProperty, CompiledBinding.Create((MainWindowViewModel viewModel) => viewModel.Shell.Preferences.NavigationDisplayMode));
        rail.Bind(NavigationView.ItemsProperty, CompiledBinding.Create((MainWindowViewModel viewModel) => viewModel.Shell.Items));
        rail.Bind(NavigationView.FooterItemsProperty, CompiledBinding.Create((MainWindowViewModel viewModel) => viewModel.Shell.FooterItems));
        rail.Bind(
            NavigationView.SelectedItemProperty,
            CompiledBinding.Create((MainWindowViewModel viewModel) => viewModel.Shell.SelectedItem, mode: BindingMode.TwoWay));

        return rail;
    }

    private void OnShellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ShellViewModel.SelectedItem) || _viewModel is null)
        {
            return;
        }

        BuildPage(_viewModel);

        // Posted: the page that is coming has to be visible and laid out before it can take the keyboard. An open dialog
        // keeps it.
        Dispatcher.UIThread.Post(
            () =>
            {
                if (!DialogHost.IsOpen)
                {
                    FocusCurrentPage();
                }
            },
            DispatcherPriority.Background);
    }

    private void BuildPage(MainWindowViewModel viewModel)
    {
        if (viewModel.Shell.IsSettingsPage && SettingsHost.Content is null)
        {
            SettingsHost.Content = new SettingsPageView { DataContext = viewModel.SettingsPage };
        }
    }

    // The dialog gives the keyboard back to what had it, which may be gone: a question asked from the settings page brings
    // the diagrams back first. Posted, for the dialog to have tried.
    private void OnDialogHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != ContentDialog.IsOpenProperty || e.GetNewValue<bool>())
        {
            return;
        }

        Dispatcher.UIThread.Post(
            () =>
            {
                bool taken = FocusManager?.GetFocusedElement() is Control { IsEffectivelyVisible: true } focused && focused != this;

                if (!DialogHost.IsOpen && !taken)
                {
                    FocusCurrentPage();
                }
            },
            DispatcherPriority.Background);
    }

    // The canvas, or the window when no diagram is open; never the canvas behind the settings page, where a key would edit a
    // diagram nobody sees.
    private void FocusCurrentPage()
    {
        if (_viewModel?.Shell.IsSettingsPage == true)
        {
            SettingsPage?.Focus();
        }
        else if (!Workspace.FocusCanvas())
        {
            Focus();
        }
    }

    // Bubbled up from the settings page: a dropdown that is open takes its own Esc first.
    private void OnSettingsKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None || e.Handled || _viewModel is null)
        {
            return;
        }

        _viewModel.Shell.ShowDiagrams();
        e.Handled = true;
    }
}
