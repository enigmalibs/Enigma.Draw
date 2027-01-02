using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The main window's binding root: it exposes each part of the window as a property and holds no logic
/// of its own.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IAppShutdown _shutdown;
    private DocumentTabViewModel? _observedTab;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindowViewModel"/> class.
    /// </summary>
    /// <param name="shell">The navigation bar and the page shown.</param>
    /// <param name="workspace">The open documents.</param>
    /// <param name="statusBar">The status bar.</param>
    /// <param name="edit">The Edit menu.</param>
    /// <param name="view">The View menu.</param>
    /// <param name="arrange">The Arrange menu.</param>
    /// <param name="palette">The shape palette.</param>
    /// <param name="inspector">The inspector panel.</param>
    /// <param name="connectors">The commands of the connector menu.</param>
    /// <param name="settings">The Settings menu.</param>
    /// <param name="settingsPage">The settings page.</param>
    /// <param name="shutdown">Ends the application.</param>
    public MainWindowViewModel(
        ShellViewModel shell,
        WorkspaceViewModel workspace,
        StatusBarViewModel statusBar,
        EditCommandsViewModel edit,
        ViewCommandsViewModel view,
        ArrangeCommandsViewModel arrange,
        PaletteViewModel palette,
        InspectorViewModel inspector,
        ConnectorCommandsViewModel connectors,
        UmlCommandsViewModel uml,
        ExportCommandsViewModel export,
        SettingsMenuViewModel settings,
        SettingsPageViewModel settingsPage,
        IAppShutdown shutdown,
        IHelpDialogService help,
        IAboutDialogService about)
    {
        Shell = shell ?? throw new ArgumentNullException(nameof(shell));
        Workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        StatusBar = statusBar ?? throw new ArgumentNullException(nameof(statusBar));
        Edit = edit ?? throw new ArgumentNullException(nameof(edit));
        View = view ?? throw new ArgumentNullException(nameof(view));
        Arrange = arrange ?? throw new ArgumentNullException(nameof(arrange));
        Palette = palette ?? throw new ArgumentNullException(nameof(palette));
        Inspector = inspector ?? throw new ArgumentNullException(nameof(inspector));
        Connectors = connectors ?? throw new ArgumentNullException(nameof(connectors));
        Uml = uml ?? throw new ArgumentNullException(nameof(uml));
        Export = export ?? throw new ArgumentNullException(nameof(export));
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        SettingsPage = settingsPage ?? throw new ArgumentNullException(nameof(settingsPage));
        _shutdown = shutdown ?? throw new ArgumentNullException(nameof(shutdown));
        ExitCommand = new RelayCommand(_shutdown.RequestExit);
        ArgumentNullException.ThrowIfNull(help);
        ArgumentNullException.ThrowIfNull(about);
        ShortcutsCommand = new AsyncRelayCommand(help.ShowAsync);
        AboutCommand = new AsyncRelayCommand(about.ShowAsync);

        Workspace.DiagramsRequested += (_, _) => Shell.ShowDiagrams();
        Workspace.PropertyChanged += OnWorkspaceChanged;
        Observe(Workspace.ActiveTab);
    }

    /// <summary>
    /// Gets the window title: the active document, a dot when it has unsaved changes, and the product.
    /// </summary>
    public string Title => Workspace.ActiveTab is { } tab
        ? $"{tab.Title}{(tab.IsDirty ? " •" : string.Empty)} — {AppInfo.DisplayName}"
        : AppInfo.DisplayName;

    /// <summary>
    /// Gets the navigation bar and the page shown.
    /// </summary>
    public ShellViewModel Shell { get; }

    /// <summary>
    /// Gets the open documents.
    /// </summary>
    public WorkspaceViewModel Workspace { get; }

    /// <summary>
    /// Gets the status bar.
    /// </summary>
    public StatusBarViewModel StatusBar { get; }

    /// <summary>
    /// Gets the Edit menu.
    /// </summary>
    public EditCommandsViewModel Edit { get; }

    /// <summary>
    /// Gets the View menu.
    /// </summary>
    public ViewCommandsViewModel View { get; }

    /// <summary>
    /// Gets the Arrange menu.
    /// </summary>
    public ArrangeCommandsViewModel Arrange { get; }

    /// <summary>
    /// Gets the shape palette.
    /// </summary>
    public PaletteViewModel Palette { get; }

    /// <summary>
    /// Gets the inspector panel.
    /// </summary>
    public InspectorViewModel Inspector { get; }

    /// <summary>
    /// Gets the commands of the connector menu.
    /// </summary>
    public ConnectorCommandsViewModel Connectors { get; }

    /// <summary>
    /// Gets the UML commands of the shape menu.
    /// </summary>
    public UmlCommandsViewModel Uml { get; }

    /// <summary>
    /// Gets the export commands.
    /// </summary>
    public ExportCommandsViewModel Export { get; }

    /// <summary>
    /// Gets the Settings menu.
    /// </summary>
    public SettingsMenuViewModel Settings { get; }

    /// <summary>
    /// Gets the settings page.
    /// </summary>
    public SettingsPageViewModel SettingsPage { get; }

    /// <summary>
    /// Gets the command behind <em>File → Exit</em>.
    /// </summary>
    public RelayCommand ExitCommand { get; }

    /// <summary>
    /// Gets <em>Help → Keyboard &amp; Mouse</em> (<c>F1</c>).
    /// </summary>
    public AsyncRelayCommand ShortcutsCommand { get; }

    /// <summary>
    /// Gets <em>Help → About Enigma Draw</em>.
    /// </summary>
    public AsyncRelayCommand AboutCommand { get; }

    /// <summary>
    /// Gets a value indicating whether closing the window must first ask about unsaved changes.
    /// </summary>
    public bool MustConfirmClose => Workspace.HasUnsavedChanges && !_shutdown.DiscardChangesOnExit;

    private void OnWorkspaceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WorkspaceViewModel.ActiveTab))
        {
            Observe(Workspace.ActiveTab);
            OnPropertyChanged(nameof(Title));
        }
    }

    private void Observe(DocumentTabViewModel? tab)
    {
        if (_observedTab is not null)
        {
            _observedTab.PropertyChanged -= OnTabChanged;
        }

        _observedTab = tab;

        if (tab is not null)
        {
            tab.PropertyChanged += OnTabChanged;
        }
    }

    private void OnTabChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DocumentTabViewModel.Title) or nameof(DocumentTabViewModel.IsDirty))
        {
            OnPropertyChanged(nameof(Title));
        }
    }
}
