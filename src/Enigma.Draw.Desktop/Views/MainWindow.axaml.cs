using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Draw.Desktop.ViewModels;

namespace Enigma.Draw.Desktop.Views;

/// <summary>
/// The application's single window: the menu bar, the content and the status bar.
/// </summary>
public partial class MainWindow : Window
{
    // Set once the user has answered every unsaved-changes question, so the Close() that follows the
    // answers is let through rather than asked about again.
    private bool _closeConfirmed;
    private bool _confirming;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow() => InitializeComponent();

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

        if (!_confirming)
        {
            _ = ConfirmAndCloseAsync(viewModel);
        }
    }

    private async Task ConfirmAndCloseAsync(MainWindowViewModel viewModel)
    {
        _confirming = true;

        try
        {
            if (await viewModel.Workspace.TryCloseAllAsync())
            {
                _closeConfirmed = true;
                Close();
            }
        }
        finally
        {
            _confirming = false;
        }
    }
}
