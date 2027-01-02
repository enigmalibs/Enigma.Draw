using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Controls.Shell;
using Enigma.Draw.Desktop.ViewModels;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The application's single window: the title bar, the menu bar, the content and the status bar.
/// </summary>
public partial class MainWindow : ShellWindow
{
    // Set once the user has answered every unsaved-changes question, so the Close() that follows the
    // answers is let through rather than asked about again.
    private bool _closeConfirmed;

    // A command rather than a task nobody awaits: what it throws reaches the application's error handler.
    private readonly AsyncRelayCommand<MainWindowViewModel> _confirmAndClose;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        _confirmAndClose = new AsyncRelayCommand<MainWindowViewModel>(ConfirmAndCloseAsync);

        // Tab cycles inside the dialog rather than leaving it for the window behind.
        KeyboardNavigation.SetTabNavigation(DialogHost, KeyboardNavigationMode.Cycle);
        DialogHost.DialogMinWidth = 360;
        DialogHost.DialogMaxWidth = 860;
        DialogHost.DialogMaxHeight = 640;
    }

    /// <summary>
    /// Puts the text being typed, on the canvas or in the inspector, into the document.
    /// </summary>
    internal void CommitPendingInput()
    {
        Workspace.CommitPendingInput();
        Inspector.CommitPendingInput();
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
}
